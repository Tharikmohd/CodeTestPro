import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { GraduationCap, Save } from 'lucide-react';
import { apiFetch } from '../api/client';
import { useAuth, UserInfo } from '../context/AuthContext';

export default function StudentProfilePage() {
  const { user, updateUser } = useAuth();
  const navigate = useNavigate();

  const [name, setName] = useState(user?.name || '');
  const [dept, setDept] = useState(user?.dept || '');
  const [college, setCollege] = useState(user?.college || '');
  const [year, setYear] = useState(user?.year || '3rd Year');
  const [batch, setBatch] = useState(user?.batch || '2026');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSaving(true);
    try {
      const updated = await apiFetch<UserInfo>('/student/profile', {
        method: 'PUT',
        body: JSON.stringify({ name, dept, college, year, batch }),
      });
      updateUser(updated);
      navigate('/topics');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Failed to save profile');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="container" style={{ maxWidth: 620, paddingTop: 40, paddingBottom: 40 }}>
      <div className="card">
        <div style={{ display: 'flex', alignItems: 'center', gap: 12, marginBottom: 20 }}>
          <span className="brand-badge" style={{ width: 42, height: 42 }}>
            <GraduationCap size={22} />
          </span>
          <div>
            <h1 style={{ fontSize: '1.4rem', fontWeight: 800 }}>Student Details</h1>
            <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem' }}>
              Complete your basic profile before selecting an assessment topic.
            </p>
          </div>
        </div>

        {error && <div className="alert alert-error">{error}</div>}

        <form onSubmit={handleSubmit}>
          <div className="field-group">
            <label className="field-label">Full Name</label>
            <input
              required
              placeholder="e.g. Aarav Sharma"
              value={name}
              onChange={(e) => setName(e.target.value)}
            />
          </div>

          <div className="grid-2">
            <div className="field-group">
              <label className="field-label">Department (Dept)</label>
              <input
                required
                placeholder="e.g. CSE / IT / ECE"
                value={dept}
                onChange={(e) => setDept(e.target.value)}
              />
            </div>

            <div className="field-group">
              <label className="field-label">College (Clg)</label>
              <input
                required
                placeholder="e.g. ABC Institute of Technology"
                value={college}
                onChange={(e) => setCollege(e.target.value)}
              />
            </div>
          </div>

          <div className="grid-2">
            <div className="field-group">
              <label className="field-label">Year</label>
              <select value={year} onChange={(e) => setYear(e.target.value)} required>
                <option value="1st Year">1st Year</option>
                <option value="2nd Year">2nd Year</option>
                <option value="3rd Year">3rd Year</option>
                <option value="4th Year">4th Year</option>
              </select>
            </div>

            <div className="field-group">
              <label className="field-label">Batch</label>
              <input
                required
                placeholder="e.g. 2023-2027 or Batch A"
                value={batch}
                onChange={(e) => setBatch(e.target.value)}
              />
            </div>
          </div>

          <button className="btn btn-primary" style={{ width: '100%', marginTop: 10 }} disabled={saving}>
            <Save size={16} />
            {saving ? 'Saving...' : 'Save & Continue to Topics'}
          </button>
        </form>
      </div>
    </div>
  );
}
