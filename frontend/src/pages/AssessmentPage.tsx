import React, { useEffect, useRef, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { CheckCircle2, Clock, Code2, FileQuestion, Play, Send, Terminal, XCircle } from 'lucide-react';
import { apiFetch } from '../api/client';

interface McqItem {
  id: number;
  questionText: string;
  optionA: string;
  optionB: string;
  optionC: string;
  optionD: string;
  marks: number;
}

interface SampleCase {
  id: number;
  input: string;
  expectedOutput: string;
}

interface CodingItem {
  id: number;
  title: string;
  description: string;
  starterCode: string;
  marks: number;
  sampleTestCases: SampleCase[];
}

interface AssessmentPayload {
  topic: {
    id: number;
    name: string;
    slug: string;
    languageKey: string;
    description: string;
    durationMinutes: number;
  };
  mcqs: McqItem[];
  codingQuestions: CodingItem[];
}

interface SampleRunResult {
  passed: number;
  total: number;
  results: {
    testCaseId: number;
    passed: boolean;
    input: string;
    expectedOutput: string;
    actualOutput: string;
    error?: string;
  }[];
}

export default function AssessmentPage() {
  const { slug } = useParams<{ slug: string }>();
  const navigate = useNavigate();

  const [data, setData] = useState<AssessmentPayload | null>(null);
  const [activeSection, setActiveSection] = useState<'mcq' | 'coding'>('mcq');
  const [mcqAnswers, setMcqAnswers] = useState<Record<number, string>>({});
  const [codingAnswers, setCodingAnswers] = useState<Record<number, string>>({});
  const [activeCodingIdx, setActiveCodingIdx] = useState(0);

  const [customInput, setCustomInput] = useState('');
  const [customOutput, setCustomOutput] = useState<{ stdout: string; stderr: string; runnerUsed: string } | null>(null);
  const [sampleResult, setSampleResult] = useState<SampleRunResult | null>(null);
  const [runningCode, setRunningCode] = useState(false);

  const [secondsLeft, setSecondsLeft] = useState<number | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const submittedRef = useRef(false);

  useEffect(() => {
    if (!slug) return;
    apiFetch<AssessmentPayload>(`/student/assessment/${slug}`)
      .then((res) => {
        setData(res);
        setSecondsLeft(res.topic.durationMinutes * 60);
        const initialCode: Record<number, string> = {};
        res.codingQuestions.forEach((c) => {
          initialCode[c.id] = c.starterCode || '';
        });
        setCodingAnswers(initialCode);
        if (res.mcqs.length === 0 && res.codingQuestions.length > 0) {
          setActiveSection('coding');
        }
      })
      .catch((err) => setError(err instanceof Error ? err.message : 'Failed to load assessment'));
  }, [slug]);

  useEffect(() => {
    if (secondsLeft === null) return;
    if (secondsLeft <= 0 && !submittedRef.current && data) {
      handleSubmit(true);
      return;
    }
    const timer = setInterval(() => {
      setSecondsLeft((s) => (s !== null && s > 0 ? s - 1 : 0));
    }, 1000);
    return () => clearInterval(timer);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [secondsLeft, data]);

  const formatTime = (secs: number) => {
    const m = Math.floor(secs / 60);
    const s = secs % 60;
    return `${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`;
  };

  const handleRunCustom = async () => {
    if (!data) return;
    const cq = data.codingQuestions[activeCodingIdx];
    if (!cq) return;

    setRunningCode(true);
    setSampleResult(null);
    setCustomOutput(null);
    try {
      const res = await apiFetch<{ success: boolean; stdout: string; stderr: string; runnerUsed: string }>(
        '/student/code/run',
        {
          method: 'POST',
          body: JSON.stringify({
            language: data.topic.languageKey,
            code: codingAnswers[cq.id] || '',
            input: customInput,
          }),
        }
      );
      setCustomOutput({ stdout: res.stdout, stderr: res.stderr, runnerUsed: res.runnerUsed });
    } catch (err: unknown) {
      setCustomOutput({
        stdout: '',
        stderr: err instanceof Error ? err.message : 'Execution failed',
        runnerUsed: 'error',
      });
    } finally {
      setRunningCode(false);
    }
  };

  const handleRunSamples = async () => {
    if (!data) return;
    const cq = data.codingQuestions[activeCodingIdx];
    if (!cq) return;

    setRunningCode(true);
    setCustomOutput(null);
    setSampleResult(null);
    try {
      const res = await apiFetch<SampleRunResult>('/student/code/run-sample', {
        method: 'POST',
        body: JSON.stringify({
          codingQuestionId: cq.id,
          code: codingAnswers[cq.id] || '',
        }),
      });
      setSampleResult(res);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Failed to run sample tests');
    } finally {
      setRunningCode(false);
    }
  };

  const handleSubmit = async (auto = false) => {
    if (!data || submittedRef.current) return;
    if (!auto && !window.confirm('Submit assessment now? Your MCQ and coding answers will be auto-graded.')) {
      return;
    }

    submittedRef.current = true;
    setSubmitting(true);
    setError(null);

    try {
      const payload = {
        topicId: data.topic.id,
        mcqAnswers: Object.entries(mcqAnswers).map(([qId, opt]) => ({
          questionId: Number(qId),
          selectedOption: opt,
        })),
        codingAnswers: Object.entries(codingAnswers).map(([qId, code]) => ({
          questionId: Number(qId),
          code,
        })),
      };

      const res = await apiFetch<{ submissionId: number }>('/student/assessment/submit', {
        method: 'POST',
        body: JSON.stringify(payload),
      });

      navigate(`/marks/${res.submissionId}`);
    } catch (err: unknown) {
      submittedRef.current = false;
      setError(err instanceof Error ? err.message : 'Submission failed');
      setSubmitting(false);
    }
  };

  const handleEditorKeyDown = (e: React.KeyboardEvent<HTMLTextAreaElement>, questionId: number) => {
    if (e.key === 'Tab') {
      e.preventDefault();
      const target = e.currentTarget;
      const start = target.selectionStart;
      const end = target.selectionEnd;
      const val = codingAnswers[questionId] || '';
      const updated = val.substring(0, start) + '    ' + val.substring(end);
      setCodingAnswers({ ...codingAnswers, [questionId]: updated });
      requestAnimationFrame(() => {
        target.selectionStart = target.selectionEnd = start + 4;
      });
    }
  };

  if (error && !data) {
    return (
      <div className="container" style={{ paddingTop: 40 }}>
        <div className="alert alert-error">{error}</div>
      </div>
    );
  }

  if (!data) {
    return <div className="container" style={{ paddingTop: 40 }}>Loading assessment...</div>;
  }

  const currentCoding = data.codingQuestions[activeCodingIdx];

  return (
    <div className="container" style={{ paddingTop: 24, paddingBottom: 48 }}>
      {/* Assessment Header */}
      <div className="card" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 16, marginBottom: 20 }}>
        <div>
          <h1 style={{ fontSize: '1.45rem', fontWeight: 800 }}>{data.topic.name} Assessment</h1>
          <p style={{ color: 'var(--text-muted)', fontSize: '0.88rem' }}>
            {Object.keys(mcqAnswers).length}/{data.mcqs.length} MCQs answered · {data.codingQuestions.length} Coding challenges
          </p>
        </div>

        <div style={{ display: 'flex', alignItems: 'center', gap: 14 }}>
          {secondsLeft !== null && (
            <span className={`badge ${secondsLeft < 300 ? 'badge-danger' : 'badge-primary'}`} style={{ fontSize: '0.95rem', padding: '8px 14px' }}>
              <Clock size={15} />
              {formatTime(secondsLeft)}
            </span>
          )}

          <button className="btn btn-success" onClick={() => handleSubmit(false)} disabled={submitting}>
            <Send size={15} />
            {submitting ? 'Auto-Grading...' : 'Submit Assessment'}
          </button>
        </div>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      {/* Section Tabs */}
      <div className="tabs">
        <button
          className={`tab-btn ${activeSection === 'mcq' ? 'active' : ''}`}
          onClick={() => setActiveSection('mcq')}
        >
          <FileQuestion size={16} />
          MCQ Questions ({data.mcqs.length})
        </button>
        <button
          className={`tab-btn ${activeSection === 'coding' ? 'active' : ''}`}
          onClick={() => setActiveSection('coding')}
        >
          <Code2 size={16} />
          Coding Challenges ({data.codingQuestions.length})
        </button>
      </div>

      {activeSection === 'mcq' ? (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 18 }}>
          {data.mcqs.length === 0 ? (
            <div className="card">No MCQ questions in this topic yet.</div>
          ) : (
            data.mcqs.map((q, idx) => {
              const options = [
                { key: 'A', label: q.optionA },
                { key: 'B', label: q.optionB },
                { key: 'C', label: q.optionC },
                { key: 'D', label: q.optionD },
              ];
              return (
                <div key={q.id} className="card">
                  <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 14, gap: 12 }}>
                    <h3 style={{ fontSize: '1.05rem', fontWeight: 700 }}>
                      Q{idx + 1}. {q.questionText}
                    </h3>
                    <span className="badge badge-primary">{q.marks} Marks</span>
                  </div>

                  <div className="grid-2">
                    {options.map((opt) => {
                      const selected = mcqAnswers[q.id] === opt.key;
                      return (
                        <label
                          key={opt.key}
                          style={{
                            display: 'flex',
                            alignItems: 'center',
                            gap: 10,
                            padding: '12px 14px',
                            borderRadius: 8,
                            cursor: 'pointer',
                            backgroundColor: selected ? 'rgba(99, 102, 241, 0.16)' : 'var(--bg-elevated)',
                            border: `1px solid ${selected ? 'var(--primary)' : 'var(--border)'}`,
                          }}
                        >
                          <input
                            type="radio"
                            name={`mcq-${q.id}`}
                            value={opt.key}
                            checked={selected}
                            onChange={() => setMcqAnswers({ ...mcqAnswers, [q.id]: opt.key })}
                            style={{ width: 'auto' }}
                          />
                          <span>
                            <strong>{opt.key}.</strong> {opt.label}
                          </span>
                        </label>
                      );
                    })}
                  </div>
                </div>
              );
            })
          )}
        </div>
      ) : (
        <div>
          {data.codingQuestions.length === 0 ? (
            <div className="card">No coding challenges in this topic yet.</div>
          ) : (
            <>
              {data.codingQuestions.length > 1 && (
                <div style={{ display: 'flex', gap: 10, marginBottom: 16, flexWrap: 'wrap' }}>
                  {data.codingQuestions.map((cq, idx) => (
                    <button
                      key={cq.id}
                      className={`btn ${activeCodingIdx === idx ? 'btn-primary' : 'btn-secondary'}`}
                      onClick={() => {
                        setActiveCodingIdx(idx);
                        setCustomOutput(null);
                        setSampleResult(null);
                      }}
                    >
                      Problem {idx + 1}: {cq.title}
                    </button>
                  ))}
                </div>
              )}

              {currentCoding && (
                <div className="grid-2" style={{ alignItems: 'start' }}>
                  {/* Left: Problem Statement */}
                  <div className="card">
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
                      <h2 style={{ fontSize: '1.25rem', fontWeight: 800 }}>{currentCoding.title}</h2>
                      <span className="badge badge-warning">{currentCoding.marks} Marks</span>
                    </div>
                    <p style={{ whiteSpace: 'pre-wrap', color: 'var(--text)', marginBottom: 20 }}>
                      {currentCoding.description}
                    </p>

                    <h3 style={{ fontSize: '0.95rem', fontWeight: 700, marginBottom: 10, color: 'var(--text-muted)' }}>
                      Sample Test Cases
                    </h3>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
                      {currentCoding.sampleTestCases.map((tc, i) => (
                        <div key={tc.id} style={{ padding: 12, borderRadius: 8, background: 'var(--bg-elevated)', border: '1px solid var(--border)' }}>
                          <div style={{ fontSize: '0.8rem', color: 'var(--text-muted)', marginBottom: 4 }}>Sample #{i + 1}</div>
                          <div style={{ fontSize: '0.86rem' }}>
                            <strong>Input:</strong>
                            <pre style={{ marginTop: 4, marginBottom: 8, color: '#a5f3fc' }}>{tc.input}</pre>
                            <strong>Expected Output:</strong>
                            <pre style={{ marginTop: 4, color: '#6ee7b7' }}>{tc.expectedOutput}</pre>
                          </div>
                        </div>
                      ))}
                    </div>
                  </div>

                  {/* Right: Code Editor & Runner */}
                  <div className="card">
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
                      <span className="badge badge-primary">
                        <Terminal size={13} /> {data.topic.name} Editor
                      </span>
                      <div style={{ display: 'flex', gap: 8 }}>
                        <button className="btn btn-secondary" onClick={handleRunCustom} disabled={runningCode} style={{ padding: '7px 12px', fontSize: '0.84rem' }}>
                          <Play size={14} /> Run Custom
                        </button>
                        <button className="btn btn-primary" onClick={handleRunSamples} disabled={runningCode} style={{ padding: '7px 12px', fontSize: '0.84rem' }}>
                          <CheckCircle2 size={14} /> {runningCode ? 'Running...' : 'Run Sample Tests'}
                        </button>
                      </div>
                    </div>

                    <textarea
                      className="code-editor"
                      rows={15}
                      value={codingAnswers[currentCoding.id] || ''}
                      onChange={(e) => setCodingAnswers({ ...codingAnswers, [currentCoding.id]: e.target.value })}
                      onKeyDown={(e) => handleEditorKeyDown(e, currentCoding.id)}
                      spellCheck={false}
                      style={{ fontSize: '0.88rem', lineHeight: 1.55, marginBottom: 14 }}
                    />

                    <div className="field-group">
                      <label className="field-label">Custom Stdin Input (optional)</label>
                      <textarea
                        rows={2}
                        className="code-editor"
                        placeholder="Enter custom input for Run Custom..."
                        value={customInput}
                        onChange={(e) => setCustomInput(e.target.value)}
                      />
                    </div>

                    {customOutput && (
                      <div style={{ padding: 12, borderRadius: 8, background: 'var(--bg-elevated)', border: '1px solid var(--border)', marginTop: 10 }}>
                        <div style={{ fontSize: '0.78rem', color: 'var(--text-muted)', marginBottom: 6 }}>
                          Output (runner: {customOutput.runnerUsed})
                        </div>
                        {customOutput.stdout && <pre style={{ color: '#6ee7b7', whiteSpace: 'pre-wrap' }}>{customOutput.stdout}</pre>}
                        {customOutput.stderr && <pre style={{ color: '#fca5a5', whiteSpace: 'pre-wrap' }}>{customOutput.stderr}</pre>}
                      </div>
                    )}

                    {sampleResult && (
                      <div style={{ marginTop: 12 }}>
                        <div className={`alert ${sampleResult.passed === sampleResult.total ? 'alert-success' : 'alert-info'}`}>
                          Passed {sampleResult.passed} / {sampleResult.total} sample test cases.
                        </div>
                        {sampleResult.results.map((r, i) => (
                          <div
                            key={i}
                            style={{
                              padding: 10,
                              borderRadius: 8,
                              marginBottom: 8,
                              background: 'var(--bg-elevated)',
                              border: `1px solid ${r.passed ? 'rgba(16,185,129,0.35)' : 'rgba(239,68,68,0.35)'}`,
                              fontSize: '0.84rem',
                            }}
                          >
                            <div style={{ display: 'flex', alignItems: 'center', gap: 6, marginBottom: 4 }}>
                              {r.passed ? <CheckCircle2 size={14} color="#10b981" /> : <XCircle size={14} color="#ef4444" />}
                              <strong>Sample #{i + 1}: {r.passed ? 'Passed' : 'Failed'}</strong>
                            </div>
                            <div>Expected: <code>{r.expectedOutput}</code> · Actual: <code>{r.actualOutput}</code></div>
                            {r.error && <div style={{ color: '#fca5a5', marginTop: 4 }}>{r.error}</div>}
                          </div>
                        ))}
                      </div>
                    )}
                  </div>
                </div>
              )}
            </>
          )}
        </div>
      )}
    </div>
  );
}
