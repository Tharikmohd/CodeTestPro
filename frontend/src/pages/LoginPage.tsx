import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { KeyRound, Mail, ShieldCheck, UserPlus } from 'lucide-react';
import { apiFetch } from '../api/client';
import { useAuth, UserInfo } from '../context/AuthContext';

export default function LoginPage() {
  const [mode, setMode] = useState<'student' | 'admin'>('student');
  const [adminMode, setAdminMode] = useState<'login' | 'register'>('login');

  const [email, setEmail] = useState('');
  const [otp, setOtp] = useState('');
  const [otpSent, setOtpSent] = useState(false);

  const [adminName, setAdminName] = useState('');
  const [password, setPassword] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [info, setInfo] = useState<string | null>(null);

  const { setSession } = useAuth();
  const navigate = useNavigate();

  const handleSendOtp = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setInfo(null);
    setLoading(true);
    try {
      const res = await apiFetch<{ message: string }>('/auth/student/send-otp', {
        method: 'POST',
        body: JSON.stringify({ email }),
      });
      setOtpSent(true);
      setInfo(res.message);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Failed to send OTP');
    } finally {
      setLoading(false);
    }
  };

  const handleVerifyOtp = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setLoading(true);
    try {
      const res = await apiFetch<{ token: string; user: UserInfo }>('/auth/student/verify-otp', {
        method: 'POST',
        body: JSON.stringify({ email, otp }),
      });
      setSession(res.token, res.user);
      navigate(res.user.isProfileComplete ? '/topics' : '/profile');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Invalid OTP');
    } finally {
      setLoading(false);
    }
  };

  const handleAdminLogin = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setInfo(null);
    setLoading(true);
    try {
      const res = await apiFetch<{ token: string; user: UserInfo }>('/auth/admin/login', {
        method: 'POST',
        body: JSON.stringify({ email, password }),
      });
      setSession(res.token, res.user);
      navigate('/admin');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Admin login failed');
    } finally {
      setLoading(false);
    }
  };

  const handleAdminRegister = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setInfo(null);
    setLoading(true);
    try {
      const res = await apiFetch<{ message: string }>('/auth/admin/register', {
        method: 'POST',
        body: JSON.stringify({ name: adminName, email, password }),
      });
      setInfo(res.message);
      setAdminName('');
      setPassword('');
      setAdminMode('login');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Admin registration failed');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div style={{ minHeight: 'calc(100vh - 64px)', display: 'grid', placeItems: 'center', padding: 24 }}>
      <div className="card" style={{ width: '100%', maxWidth: 460 }}>
        <div style={{ textAlign: 'center', marginBottom: 24 }}>
          <h1 style={{ fontSize: '1.65rem', fontWeight: 800, marginBottom: 6 }}>Welcome to CodeTestPro</h1>
          <p style={{ color: 'var(--text-muted)', fontSize: '0.92rem' }}>
            MCQ & Live Coding Assessment Platform
          </p>
        </div>

        <div className="tabs" style={{ justifyContent: 'center', marginBottom: 20 }}>
          <button
            type="button"
            className={`tab-btn ${mode === 'student' ? 'active' : ''}`}
            onClick={() => {
              setMode('student');
              setError(null);
              setInfo(null);
            }}
          >
            <Mail size={16} />
            Student (Email OTP)
          </button>
          <button
            type="button"
            className={`tab-btn ${mode === 'admin' ? 'active' : ''}`}
            onClick={() => {
              setMode('admin');
              setError(null);
              setInfo(null);
            }}
          >
            <ShieldCheck size={16} />
            Admin
          </button>
        </div>

        {error && <div className="alert alert-error">{error}</div>}
        {info && <div className="alert alert-info">{info}</div>}

        {mode === 'student' ? (
          !otpSent ? (
            <form onSubmit={handleSendOtp}>
              <div className="field-group">
                <label className="field-label">Student Email Address</label>
                <input
                  type="email"
                  required
                  placeholder="student@college.edu"
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                />
              </div>
              <button className="btn btn-primary" style={{ width: '100%', marginTop: 8 }} disabled={loading}>
                {loading ? 'Sending OTP...' : 'Send Login OTP'}
              </button>
            </form>
          ) : (
            <form onSubmit={handleVerifyOtp}>
              <div className="field-group">
                <label className="field-label">Email</label>
                <input type="email" value={email} disabled />
              </div>
              <div className="field-group">
                <label className="field-label">6-Digit OTP</label>
                <input
                  type="text"
                  required
                  maxLength={6}
                  placeholder="Enter 6-digit OTP"
                  value={otp}
                  onChange={(e) => setOtp(e.target.value)}
                  style={{ letterSpacing: '0.2em', fontWeight: 700, textAlign: 'center', fontSize: '1.1rem' }}
                />
              </div>
              <div style={{ display: 'flex', gap: 10, marginTop: 8 }}>
                <button
                  type="button"
                  className="btn btn-secondary"
                  onClick={() => {
                    setOtpSent(false);
                    setOtp('');
                    setInfo(null);
                  }}
                >
                  Change Email
                </button>
                <button className="btn btn-primary" style={{ flex: 1 }} disabled={loading}>
                  {loading ? 'Verifying...' : 'Verify & Login'}
                </button>
              </div>
            </form>
          )
        ) : (
          <div>
            <div style={{ display: 'flex', gap: 8, marginBottom: 16 }}>
              <button
                type="button"
                className={`btn ${adminMode === 'login' ? 'btn-primary' : 'btn-secondary'}`}
                style={{ flex: 1, padding: '8px 12px', fontSize: '0.86rem' }}
                onClick={() => {
                  setAdminMode('login');
                  setError(null);
                  setInfo(null);
                }}
              >
                <KeyRound size={14} /> Sign In
              </button>
              <button
                type="button"
                className={`btn ${adminMode === 'register' ? 'btn-primary' : 'btn-secondary'}`}
                style={{ flex: 1, padding: '8px 12px', fontSize: '0.86rem' }}
                onClick={() => {
                  setAdminMode('register');
                  setError(null);
                  setInfo(null);
                }}
              >
                <UserPlus size={14} /> Register Admin
              </button>
            </div>

            {adminMode === 'login' ? (
              <form onSubmit={handleAdminLogin}>
                <div className="field-group">
                  <label className="field-label">Admin Email</label>
                  <input
                    type="email"
                    required
                    placeholder="admin@yourdomain.com"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                  />
                </div>
                <div className="field-group">
                  <label className="field-label">Password</label>
                  <input
                    type="password"
                    required
                    placeholder="Enter admin password"
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                  />
                </div>
                <button className="btn btn-primary" style={{ width: '100%', marginTop: 8 }} disabled={loading}>
                  <KeyRound size={16} />
                  {loading ? 'Signing in...' : 'Sign In as Admin'}
                </button>
              </form>
            ) : (
              <form onSubmit={handleAdminRegister}>
                <div className="field-group">
                  <label className="field-label">Full Name</label>
                  <input
                    type="text"
                    required
                    placeholder="e.g. Dr. Priya Nair"
                    value={adminName}
                    onChange={(e) => setAdminName(e.target.value)}
                  />
                </div>
                <div className="field-group">
                  <label className="field-label">Admin Email</label>
                  <input
                    type="email"
                    required
                    placeholder="admin@yourdomain.com"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                  />
                </div>
                <div className="field-group">
                  <label className="field-label">Password (min 6 characters)</label>
                  <input
                    type="password"
                    required
                    minLength={6}
                    placeholder="Create a strong password"
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                  />
                </div>
                <button className="btn btn-primary" style={{ width: '100%', marginTop: 8 }} disabled={loading}>
                  <UserPlus size={16} />
                  {loading ? 'Creating Account...' : 'Register & Send Confirmation Link'}
                </button>
              </form>
            )}
          </div>
        )}
      </div>
    </div>
  );
}
