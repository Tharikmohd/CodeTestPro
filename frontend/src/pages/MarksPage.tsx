import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowLeft, Award, CheckCircle2, Code2, FileCheck2, XCircle } from 'lucide-react';
import { apiFetch } from '../api/client';

interface McqReview {
  Id: number;
  QuestionText: string;
  SelectedOption: string;
  CorrectOption: string;
  IsCorrect: boolean;
  AwardedMarks: number;
  MaxMarks: number;
}

interface TestCaseReview {
  TestCaseId: number;
  IsSample: boolean;
  Passed: boolean;
  Input: string;
  ExpectedOutput: string;
  ActualOutput: string;
  Error?: string;
}

interface CodingReview {
  Id: number;
  Title: string;
  SubmittedCode: string;
  PassedCases: number;
  TotalCases: number;
  AwardedMarks: number;
  MaxMarks: number;
  TestResults: TestCaseReview[];
}

interface SubmissionDetails {
  id: number;
  topicName: string;
  student: {
    name?: string;
    email?: string;
    dept?: string;
    college?: string;
    year?: string;
    batch?: string;
  };
  mcqScore: number;
  mcqTotal: number;
  codingScore: number;
  codingTotal: number;
  totalScore: number;
  maxScore: number;
  percentage: number;
  submittedAt: string;
  mcqBreakdown: McqReview[];
  codingBreakdown: CodingReview[];
}

export default function MarksPage() {
  const { id } = useParams<{ id: string }>();
  const [data, setData] = useState<SubmissionDetails | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!id) return;
    apiFetch<SubmissionDetails>(`/student/marks/${id}`)
      .then(setData)
      .catch((err) => setError(err instanceof Error ? err.message : 'Failed to load marks'));
  }, [id]);

  if (error) {
    return (
      <div className="container" style={{ paddingTop: 40 }}>
        <div className="alert alert-error">{error}</div>
        <Link to="/topics" className="btn btn-secondary">Back to Topics</Link>
      </div>
    );
  }

  if (!data) {
    return <div className="container" style={{ paddingTop: 40 }}>Loading marks report...</div>;
  }

  return (
    <div className="container" style={{ paddingTop: 32, paddingBottom: 48 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 24, flexWrap: 'wrap', gap: 12 }}>
        <div>
          <span className="badge badge-success" style={{ marginBottom: 8 }}>
            <Award size={14} /> Assessment Auto-Graded
          </span>
          <h1 style={{ fontSize: '1.8rem', fontWeight: 800 }}>{data.topicName} — Marks Report</h1>
          <p style={{ color: 'var(--text-muted)', fontSize: '0.92rem' }}>
            {data.student.name} ({data.student.dept} · {data.student.college} · {data.student.year} · Batch {data.student.batch})
          </p>
        </div>

        <Link to="/topics" className="btn btn-secondary">
          <ArrowLeft size={16} /> Back to Topics
        </Link>
      </div>

      {/* Summary Cards */}
      <div className="grid-3" style={{ marginBottom: 28 }}>
        <div className="card">
          <div style={{ color: 'var(--text-muted)', fontSize: '0.85rem', marginBottom: 6 }}>Total Score</div>
          <div style={{ fontSize: '2rem', fontWeight: 800 }}>
            {data.totalScore} <span style={{ fontSize: '1.1rem', color: 'var(--text-muted)' }}>/ {data.maxScore}</span>
          </div>
          <div style={{ marginTop: 8 }}>
            <span className={`badge ${data.percentage >= 50 ? 'badge-success' : 'badge-danger'}`}>
              {data.percentage}% Overall
            </span>
          </div>
        </div>

        <div className="card">
          <div style={{ color: 'var(--text-muted)', fontSize: '0.85rem', marginBottom: 6 }}>MCQ Auto-Graded</div>
          <div style={{ fontSize: '2rem', fontWeight: 800 }}>
            {data.mcqScore} <span style={{ fontSize: '1.1rem', color: 'var(--text-muted)' }}>/ {data.mcqTotal}</span>
          </div>
          <div style={{ marginTop: 8, color: 'var(--text-muted)', fontSize: '0.85rem' }}>
            {data.mcqBreakdown.filter((m) => m.IsCorrect).length} of {data.mcqBreakdown.length} correct
          </div>
        </div>

        <div className="card">
          <div style={{ color: 'var(--text-muted)', fontSize: '0.85rem', marginBottom: 6 }}>Coding Auto-Validated</div>
          <div style={{ fontSize: '2rem', fontWeight: 800 }}>
            {data.codingScore} <span style={{ fontSize: '1.1rem', color: 'var(--text-muted)' }}>/ {data.codingTotal}</span>
          </div>
          <div style={{ marginTop: 8, color: 'var(--text-muted)', fontSize: '0.85rem' }}>
            Evaluated against sample & hidden test cases
          </div>
        </div>
      </div>

      {/* MCQ Breakdown */}
      <div className="card" style={{ marginBottom: 24 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 10, marginBottom: 16 }}>
          <FileCheck2 size={20} color="#6366f1" />
          <h2 style={{ fontSize: '1.2rem', fontWeight: 700 }}>MCQ Breakdown</h2>
        </div>

        <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          {data.mcqBreakdown.map((m, idx) => (
            <div
              key={m.Id}
              style={{
                padding: 14,
                borderRadius: 10,
                background: 'var(--bg-elevated)',
                border: `1px solid ${m.IsCorrect ? 'rgba(16,185,129,0.35)' : 'rgba(239,68,68,0.35)'}`,
              }}
            >
              <div style={{ display: 'flex', justifyContent: 'space-between', gap: 12, marginBottom: 6 }}>
                <strong>Q{idx + 1}. {m.QuestionText}</strong>
                <span className={`badge ${m.IsCorrect ? 'badge-success' : 'badge-danger'}`}>
                  {m.IsCorrect ? <CheckCircle2 size={13} /> : <XCircle size={13} />}
                  {m.AwardedMarks} / {m.MaxMarks}
                </span>
              </div>
              <div style={{ fontSize: '0.86rem', color: 'var(--text-muted)' }}>
                Your Answer: <strong>{m.SelectedOption || 'Not Answered'}</strong> · Correct Answer:{' '}
                <strong style={{ color: '#6ee7b7' }}>{m.CorrectOption}</strong>
              </div>
            </div>
          ))}
        </div>
      </div>

      {/* Coding Breakdown */}
      <div className="card">
        <div style={{ display: 'flex', alignItems: 'center', gap: 10, marginBottom: 16 }}>
          <Code2 size={20} color="#22d3ee" />
          <h2 style={{ fontSize: '1.2rem', fontWeight: 700 }}>Coding Test Case Validation</h2>
        </div>

        <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          {data.codingBreakdown.map((c) => (
            <div key={c.Id} style={{ padding: 16, borderRadius: 10, background: 'var(--bg-elevated)', border: '1px solid var(--border)' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
                <h3 style={{ fontSize: '1.05rem', fontWeight: 700 }}>{c.Title}</h3>
                <span className={`badge ${c.PassedCases === c.TotalCases ? 'badge-success' : 'badge-warning'}`}>
                  {c.PassedCases} / {c.TotalCases} Test Cases Passed · {c.AwardedMarks} / {c.MaxMarks} Marks
                </span>
              </div>

              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Case</th>
                      <th>Type</th>
                      <th>Status</th>
                      <th>Input</th>
                      <th>Expected</th>
                      <th>Actual</th>
                    </tr>
                  </thead>
                  <tbody>
                    {c.TestResults.map((tr, i) => (
                      <tr key={i}>
                        <td>#{i + 1}</td>
                        <td>{tr.IsSample ? 'Sample' : 'Hidden'}</td>
                        <td>
                          <span className={`badge ${tr.Passed ? 'badge-success' : 'badge-danger'}`}>
                            {tr.Passed ? 'Passed' : 'Failed'}
                          </span>
                        </td>
                        <td><code>{tr.Input}</code></td>
                        <td><code>{tr.ExpectedOutput}</code></td>
                        <td>
                          <code>{tr.ActualOutput}</code>
                          {tr.Error && <div style={{ color: '#fca5a5', fontSize: '0.78rem' }}>{tr.Error}</div>}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
