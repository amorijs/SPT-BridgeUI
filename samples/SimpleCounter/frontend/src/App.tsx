import { useEffect, useState } from "react";
import {
  decrementCounter,
  getCounterHistory,
  getCounterState,
  incrementCounter,
  resetCounter,
} from "./api/api-client";
import type {
  CounterAction,
  CounterEvent,
  CounterState,
} from "./api/api-types";
import "./App.css";

function App() {
  const [state, setState] = useState<CounterState | null>(null);
  const [history, setHistory] = useState<CounterEvent[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Fetch initial state
  useEffect(() => {
    Promise.all([getCounterState(), getCounterHistory()])
      .then(([counterState, counterHistory]) => {
        setState(counterState);
        setHistory(counterHistory);
        setLoading(false);
      })
      .catch((err) => {
        setError(err.message);
        setLoading(false);
      });
  }, []);

  const handleIncrement = async (amount: number = 1) => {
    try {
      // Fully typed! TypeScript knows this expects { amount: number }
      const newState = await incrementCounter({ amount });
      setState(newState);
      setHistory(newState.history ?? []);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to increment");
    }
  };

  const handleDecrement = async (amount: number = 1) => {
    try {
      // Fully typed! TypeScript knows this expects { amount: number }
      const newState = await decrementCounter({ amount });
      setState(newState);
      setHistory(newState.history ?? []);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to decrement");
    }
  };

  const handleReset = async () => {
    try {
      const newState = await resetCounter();
      setState(newState);
      setHistory(newState.history ?? []);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to reset");
    }
  };

  const formatTime = (timestamp: string) => {
    return new Date(timestamp).toLocaleTimeString();
  };

  const getActionIcon = (action: CounterAction) => {
    switch (action) {
      case 0:
        return "▲"; // Increment
      case 1:
        return "▼"; // Decrement
      case 2:
        return "↺"; // Reset
      default:
        return "•";
    }
  };

  const getActionClass = (action: CounterAction) => {
    switch (action) {
      case 0:
        return "action-increment";
      case 1:
        return "action-decrement";
      case 2:
        return "action-reset";
      default:
        return "";
    }
  };

  if (loading) {
    return (
      <div className="app">
        <div className="loading">Loading...</div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="app">
        <div className="error">
          <h2>Connection Error</h2>
          <p>{error}</p>
          <button onClick={() => window.location.reload()}>Retry</button>
        </div>
      </div>
    );
  }

  return (
    <div className="app">
      <header className="header">
        <div className="logo">SPT</div>
        <h1>Counter Module</h1>
      </header>

      <main className="main">
        <section className="counter-section">
          <div className="counter-display">
            <span className="counter-label">VALUE</span>
            <span className="counter-value">{state?.count ?? 0}</span>
          </div>

          <div className="counter-controls">
            <button
              className="btn btn-decrement"
              onClick={() => handleDecrement(5)}
            >
              <span className="btn-icon">−5</span>
              <span className="btn-label">DEC 5</span>
            </button>
            <button
              className="btn btn-decrement"
              onClick={() => handleDecrement(1)}
            >
              <span className="btn-icon">−</span>
              <span className="btn-label">DEC</span>
            </button>
            <button className="btn btn-reset" onClick={handleReset}>
              <span className="btn-icon">↺</span>
              <span className="btn-label">RST</span>
            </button>
            <button
              className="btn btn-increment"
              onClick={() => handleIncrement(1)}
            >
              <span className="btn-icon">+</span>
              <span className="btn-label">INC</span>
            </button>
            <button
              className="btn btn-increment"
              onClick={() => handleIncrement(5)}
            >
              <span className="btn-icon">+5</span>
              <span className="btn-label">INC 5</span>
            </button>
          </div>

          {state?.lastUpdated && (
            <div className="last-updated">
              Last update: {formatTime(state.lastUpdated)}
            </div>
          )}
        </section>

        <section className="history-section">
          <h2 className="section-title">
            <span className="section-icon">◉</span>
            Operation Log
          </h2>

          {history.length === 0 ? (
            <div className="history-empty">No operations recorded</div>
          ) : (
            <div className="history-list">
              {history
                .slice()
                .reverse()
                .slice(0, 10)
                .map((event, index) => (
                  <div
                    key={index}
                    className={`history-item ${getActionClass(event.action)}`}
                  >
                    <span className="history-icon">
                      {getActionIcon(event.action)}
                    </span>
                    <span className="history-values">
                      {event.previousValue} → {event.newValue}
                    </span>
                    <span className="history-time">
                      {formatTime(event.timestamp)}
                    </span>
                  </div>
                ))}
            </div>
          )}
        </section>
      </main>

      <footer className="footer">
        <span>SPT Web UI SDK Demo</span>
        <span className="separator">•</span>
        <span>React + TypeScript</span>
      </footer>
    </div>
  );
}

export default App;
