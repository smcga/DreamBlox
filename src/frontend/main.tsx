import React, { useEffect, useMemo, useState } from 'react';
import { createRoot } from 'react-dom/client';
import { Settings, TaskRun } from '../shared/types.js';
import './styles.css';

const apiBase = 'http://localhost:3001';

function App() {
  const [templates, setTemplates] = useState<{ templateId: string; name: string }[]>([]);
  const [prompt, setPrompt] = useState('Add a bright spawn area and simple obby checkpoints.');
  const [selectedTemplate, setSelectedTemplate] = useState('roblox-alpha-one');
  const [tasks, setTasks] = useState<TaskRun[]>([]);
  const [activeTaskId, setActiveTaskId] = useState<string | null>(null);
  const [feedback, setFeedback] = useState('');
  const [settings, setSettings] = useState<Settings | null>(null);
  const [isParentView, setIsParentView] = useState(false);

  const activeTask = useMemo(() => tasks.find((task) => task.taskRunId === activeTaskId) ?? tasks[0], [tasks, activeTaskId]);

  useEffect(() => {
    void fetch(`${apiBase}/api/templates`).then((r) => r.json()).then(setTemplates);
    void fetch(`${apiBase}/api/settings`).then((r) => r.json()).then(setSettings);
    const timer = setInterval(() => {
      void fetch(`${apiBase}/api/tasks`).then((r) => r.json()).then((history) => {
        setTasks(history);
        const running = history.find((task: TaskRun) => task.status === 'running');
        setActiveTaskId(running?.taskRunId ?? activeTaskId);
      });
    }, 1500);
    return () => clearInterval(timer);
  }, []);

  const submit = async () => {
    const finalPrompt = feedback ? `${prompt}\nFeedback: ${feedback}` : prompt;
    const response = await fetch(`${apiBase}/api/tasks`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ prompt: finalPrompt, templateId: selectedTemplate })
    });
    if (!response.ok) {
      alert((await response.json()).message);
      return;
    }
    const task = (await response.json()) as TaskRun;
    setActiveTaskId(task.taskRunId);
    setFeedback('');
  };

  const cancel = async () => {
    if (!activeTask) return;
    await fetch(`${apiBase}/api/tasks/${activeTask.taskRunId}/cancel`, { method: 'POST' });
  };

  const saveSettings = async () => {
    if (!settings) return;
    await fetch(`${apiBase}/api/settings`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(settings)
    });
  };

  return (
    <div className="app">
      <h1>DreamBlox</h1>
      <button onClick={() => setIsParentView((value) => !value)}>{isParentView ? 'Switch to Child View' : 'Switch to Parent/Developer View'}</button>
      {!isParentView && (
        <section>
          <label>Project template</label>
          <select value={selectedTemplate} onChange={(e) => setSelectedTemplate(e.target.value)}>
            {templates.map((template) => (
              <option value={template.templateId} key={template.templateId}>{template.name}</option>
            ))}
          </select>
          <label>What should we change?</label>
          <textarea rows={6} value={prompt} onChange={(e) => setPrompt(e.target.value)} />
          <button onClick={submit}>Build my change</button>
          <button onClick={cancel}>Cancel current task</button>
          <p><strong>Status:</strong> {activeTask?.childUiState ?? 'Thinking'}</p>
          <div className="result">
            {activeTask?.status === 'succeeded' && <p>Ready to try</p>}
            {activeTask?.status === 'failed' && (
              <p>{activeTask.failureReason === 'SetupFailure' ? 'The project tools need fixing by an adult.' : "I couldn’t finish this one. Try asking for a smaller change."}</p>
            )}
          </div>
          <label>It’s broken / change this</label>
          <textarea rows={3} value={feedback} onChange={(e) => setFeedback(e.target.value)} />
          <h2>Task history</h2>
          <ul>
            {tasks.map((task) => (
              <li key={task.taskRunId} onClick={() => setActiveTaskId(task.taskRunId)}>{task.createdAt} - {task.status} - attempts {task.attemptCount}</li>
            ))}
          </ul>
        </section>
      )}
      {isParentView && settings && (
        <section>
          <h2>Parent / Developer Panel</h2>
          <label>API base URL placeholder</label>
          <input value={settings.apiBaseUrl} onChange={(e) => setSettings({ ...settings, apiBaseUrl: e.target.value })} />
          <label>Model name</label>
          <input value={settings.modelName} onChange={(e) => setSettings({ ...settings, modelName: e.target.value })} />
          <label>Retry limit</label>
          <input type="number" value={settings.retryLimit} onChange={(e) => setSettings({ ...settings, retryLimit: Number(e.target.value) })} />
          <label>Timeout (ms)</label>
          <input type="number" value={settings.timeoutMs} onChange={(e) => setSettings({ ...settings, timeoutMs: Number(e.target.value) })} />
          <label>Budget placeholder</label>
          <input value={settings.budget} onChange={(e) => setSettings({ ...settings, budget: e.target.value })} />
          <button onClick={saveSettings}>Save settings</button>
          <h3>Current task metadata</h3>
          <pre>{JSON.stringify(activeTask, null, 2)}</pre>
          <h3>Attempt diagnostics</h3>
          <pre>{JSON.stringify(activeTask?.attempts ?? [], null, 2)}</pre>
        </section>
      )}
    </div>
  );
}

createRoot(document.getElementById('root')!).render(<App />);
