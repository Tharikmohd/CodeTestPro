import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { ArrowRight, Award, Clock, Code, FileQuestion, Terminal } from 'lucide-react';
import { apiFetch } from '../api/client';
import { useAuth } from '../context/AuthContext';

interface TopicCard {
  id: number;
  name: string;
  slug: string;
  languageKey: string;
  description: string;
  durationMinutes: number;
  mcqCount: number;
  codingCount: number;
  totalMarks: number;
}

interface PastSubmission {
  id: number;
  topicName: string;
  topicSlug: string;
  mcqScore: number;
  mcqTotal: number;
  codingScore: number;
  codingTotal: number;
  totalScore: number;
  maxScore: number;
  percentage: number;
  submittedAt: string;
}

export default function TopicSelectionPage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [topics, setTopics] = useState<TopicCard[]>([]);
  const [history, setHistory] = useState<PastSubmission[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    Promise.all([
      apiFetch<TopicCard[]>('/student/topics'),
      apiFetch<PastSubmission[]>('/student/marks'),
    ])
      .then(([t, h]) => {
        setTopics(t);
        setHistory(h);
      })
      .finally(() => setLoading(false));
  }, []);

  if (loading) {
    return <div className="container" style={{ paddingTop: 48 }}>Loading topics...</div>;
  }

  return (
    <div className="container" style={{ paddingTop: 36, paddingBottom: 48 }}>
      <div style={{ marginBottom: 28 }}>
        <h1 style={{ fontSize: '1.85rem', fontWeight: 800, marginBottom: 6 }}>
          Select Assessment Topic
        </h1>
        <p style={{ color: 'var(--text-muted)' }}>
          Welcome, <strong>{user?.name}</strong> ({user?.dept} · {user?.college} · {user?.year} · Batch {user?.batch}). Choose a track to begin your auto-graded assessment.
        </p>
      </div>

      <div className="grid-3" style={{ marginBottom: 44 }}>
        {topics.map((t) => (
          <div key={t.id} className="card" style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between' }}>
            <div>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 14 }}>
                <span className="brand-badge" style={{ width: 42, height: 42 }}>
                  <Terminal size={20} />
                </span>
                <div style={{ display: 'flex', gap: 8 }}>
                  <span className="badge badge-success" style={{ textTransform: 'uppercase' }}>{t.languageKey}</span>
                  <span className="badge badge-primary">{t.totalMarks} Marks</span>
                </div>
              </div>

              <h2 style={{ fontSize: '1.35rem', fontWeight: 800, marginBottom: 8 }}>{t.name}</h2>
              <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem', marginBottom: 18 }}>
                {t.description}
              </p>

              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 10, marginBottom: 20, fontSize: '0.84rem', color: 'var(--text-muted)' }}>
                <span className="badge badge-success">
                  <FileQuestion size={13} /> {t.mcqCount} MCQs
                </span>
                <span className="badge badge-warning">
                  <Code size={13} /> {t.codingCount} Coding
                </span>
                <span className="badge badge-primary">
                  <Clock size={13} /> {t.durationMinutes} min
                </span>
              </div>
            </div>

            <button
              className="btn btn-primary"
              style={{ width: '100%' }}
              onClick={() => navigate(`/assessment/${t.slug}`)}
            >
              Start {t.name} Assessment
              <ArrowRight size={16} />
            </button>
          </div>
        ))}
      </div>

      {history.length > 0 && (
        <div className="card">
          <div style={{ display: 'flex', alignItems: 'center', gap: 10, marginBottom: 16 }}>
            <Award size={20} color="#22d3ee" />
            <h2 style={{ fontSize: '1.2rem', fontWeight: 700 }}>Your Completed Assessments</h2>
          </div>

          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Topic</th>
                  <th>MCQ Score</th>
                  <th>Coding Score</th>
                  <th>Total</th>
                  <th>Percentage</th>
                  <th>Submitted</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                {history.map((h) => (
                  <tr key={h.id}>
                    <td><strong>{h.topicName}</strong></td>
                    <td>{h.mcqScore} / {h.mcqTotal}</td>
                    <td>{h.codingScore} / {h.codingTotal}</td>
                    <td><strong>{h.totalScore} / {h.maxScore}</strong></td>
                    <td>
                      <span className={`badge ${h.percentage >= 50 ? 'badge-success' : 'badge-danger'}`}>
                        {h.percentage}%
                      </span>
                    </td>
                    <td style={{ color: 'var(--text-muted)' }}>
                      {new Date(h.submittedAt).toLocaleString()}
                    </td>
                    <td>
                      <Link to={`/marks/${h.id}`} className="btn btn-secondary" style={{ padding: '6px 12px', fontSize: '0.82rem' }}>
                        View Marks
                      </Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}
