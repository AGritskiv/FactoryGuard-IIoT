# FactoryGuard IIoT — Industrial Predictive Maintenance & Live Siemens PLC HMI

An Industrial IoT (IIoT) predictive maintenance and Human-Machine Interface (HMI) platform built with **.NET 8 (Clean Architecture + SignalR)** and **Python (FastAPI + Scikit-Learn Isolation Forest + LLM)**. Designed to bridge industrial automation (Siemens S7-1500 PLC telemetry) with real-time anomaly detection and AI-assisted field maintenance.

## Key Features

- **Real-Time Web HMI Dashboard (SignalR):** Live bidirectional WebSocket streaming of industrial sensor telemetry (Motor Temperature, Vibration mm/s, Spindle RPM, Line Pressure) and equipment Health Score.
- **Unsupervised ML Anomaly Detection (Isolation Forest):** Scikit-Learn model trained on nominal ISO 10816 operating baselines to detect bearing wear and thermal anomalies before failure.
- **AI Maintenance Copilot:** Automated generation of actionable troubleshooting steps for field technicians upon anomaly detection.
- **PostgreSQL Telemetry & Incident History:** Persistent storage of sensor readings and operator-acknowledged maintenance incidents.

## Quick Start

1. Copy `.env.example` to `.env` and replace `POSTGRES_PASSWORD` with a strong local password.
2. Copy `FactoryGuard.AI/.env.example` to `FactoryGuard.AI/.env` and add your `DEEPSEEK_API_KEY`.
3. Start all services using Docker Compose:
   ```bash
   docker compose up --build -d
   ```
4. Open `http://localhost:5124` to start the PLC telemetry stream or inject simulated bearing faults.

For local runs outside Docker, configure `ConnectionStrings__DefaultConnection` with your local PostgreSQL connection string instead of the placeholder in `appsettings.json`.
