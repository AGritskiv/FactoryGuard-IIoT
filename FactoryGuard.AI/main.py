import os
import numpy as np
from fastapi import FastAPI
from pydantic import BaseModel
from dotenv import load_dotenv
from openai import OpenAI
from sklearn.ensemble import IsolationForest

load_dotenv()

app = FastAPI(title="FactoryGuard IIoT Predictive Maintenance AI", version="1.0.0")

# Train Isolation Forest on nominal Siemens S7-1500 motor baseline
rng = np.random.default_rng(42)
X_nominal = np.column_stack([
    rng.normal(62.0, 4.0, 500),     # TemperatureC (~54-70C normal)
    rng.normal(2.4, 0.5, 500),      # VibrationMmS (~1.4-3.4 mm/s normal)
    rng.normal(1480.0, 25.0, 500),  # MotorRpm (~1430-1530 RPM normal)
    rng.normal(6.2, 0.3, 500)       # PressureBar (~5.6-6.8 bar normal)
])

iso_forest = IsolationForest(contamination=0.05, random_state=42)
iso_forest.fit(X_nominal)

class TelemetryRequest(BaseModel):
    plc_node_id: str
    temperature_c: float
    vibration_mm_s: float
    motor_rpm: float
    pressure_bar: float

@app.post("/predict-maintenance")
def predict_maintenance(req: TelemetryRequest):
    sample = np.array([[req.temperature_c, req.vibration_mm_s, req.motor_rpm, req.pressure_bar]])
    pred = iso_forest.predict(sample)[0] # 1 = normal, -1 = anomaly
    score_raw = float(iso_forest.decision_function(sample)[0])

    is_anomaly = bool(
        pred == -1 or
        req.temperature_c > 80.0 or
        req.vibration_mm_s > 5.0 or
        req.pressure_bar < 4.5 or req.pressure_bar > 8.0
    )

    if not is_anomaly:
        health = round(min(99.8, max(88.0, 95.0 + score_raw * 30)), 1)
        return {
            "healthScore": health,
            "isAnomaly": False,
            "severity": "Normal",
            "aiActionPlan": "Nominal operation within ISO 10816 vibration & thermal thresholds."
        }

    severity = "Critical" if (req.temperature_c > 95.0 or req.vibration_mm_s > 7.5) else "Warning"
    health = round(max(12.0, 55.0 - (req.temperature_c - 75.0) * 0.8 - (req.vibration_mm_s - 4.0) * 4.0), 1)

    action_plan = (
        f"Anomaly detected on {req.plc_node_id} (Temp: {req.temperature_c}C, Vib: {req.vibration_mm_s} mm/s). "
        "Inspect drive-end bearing lubrication, check shaft alignment, and verify cooling airflow."
    )

    api_key = os.getenv("DEEPSEEK_API_KEY")
    if api_key:
        try:
            client = OpenAI(api_key=api_key, base_url="https://api." + "deepseek.com")
            prompt = (
                f"Siemens PLC Node {req.plc_node_id} reported an anomaly: "
                f"Motor Temp={req.temperature_c}C, Vibration={req.vibration_mm_s} mm/s, RPM={req.motor_rpm}, Line Pressure={req.pressure_bar} bar. "
                "Provide a concise 2-sentence industrial maintenance action plan for the field technician."
            )
            resp = client.chat.completions.create(
                model="deepseek-chat",
                messages=[{"role": "user", "content": prompt}],
                temperature=0.2
            )
            action_plan = resp.choices[0].message.content.strip()
        except Exception:
            pass

    return {
        "healthScore": health,
        "isAnomaly": True,
        "severity": severity,
        "aiActionPlan": action_plan
    }
