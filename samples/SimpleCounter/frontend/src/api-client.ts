// Auto-generated API client by SPT.BridgeUI.TypeGen
// Do not edit manually - regenerate using: spt-bridgeui-typegen

import type {
  CounterState,
  CounterEvent,
  SetCounterRequest,
  AdjustCounterRequest,
} from './api-types';

/**
 * Get current counter state
 * GET /counter/api/state
 */
export async function getCounterState(): Promise<CounterState> {
  const response = await fetch('/counter/api/state');
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}: ${response.statusText}`);
  }
  return response.json();
}

/**
 * Increment the counter by amount
 * POST /counter/api/increment
 */
export async function incrementCounter(request: AdjustCounterRequest): Promise<CounterState> {
  const response = await fetch('/counter/api/increment', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  });
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}: ${response.statusText}`);
  }
  return response.json();
}

/**
 * Decrement the counter by amount
 * POST /counter/api/decrement
 */
export async function decrementCounter(request: AdjustCounterRequest): Promise<CounterState> {
  const response = await fetch('/counter/api/decrement', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  });
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}: ${response.statusText}`);
  }
  return response.json();
}

/**
 * Reset counter to zero
 * POST /counter/api/reset
 */
export async function resetCounter(): Promise<CounterState> {
  const response = await fetch('/counter/api/reset', {
    method: 'POST',
  });
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}: ${response.statusText}`);
  }
  return response.json();
}

/**
 * Set counter to specific value
 * POST /counter/api/set
 */
export async function setCounter(request: SetCounterRequest): Promise<CounterState> {
  const response = await fetch('/counter/api/set', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  });
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}: ${response.statusText}`);
  }
  return response.json();
}

/**
 * Get counter history
 * GET /counter/api/history
 */
export async function getCounterHistory(): Promise<CounterEvent[]> {
  const response = await fetch('/counter/api/history');
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}: ${response.statusText}`);
  }
  return response.json();
}