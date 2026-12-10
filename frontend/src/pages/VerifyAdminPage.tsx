import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { CheckCircle2, XCircle } from 'lucide-react';
import { apiFetch } from '../api/client';

export default function VerifyAdminPage() {
  const [params] = useSearchParams();
  const [status, setStatus] = useState<'verifying' | 'success' | 'error'>('verifying');
  const [message, setMessage] = useState('Verifying your admin account...');

  useEffect(() => {
    const email = params.get('email') || '';
    const token = params.get('token') || '';

    if (!email || !token) {
      setStatus('error');
      setMessage('Invalid verification link.');
      return;
    }

    apiFetch<{ message: string }>(
      `/auth/admin/verify-email?email=${encodeURIComponent(email)}&token=${encodeURIComponent(token)}`
    )
      .then((res) => {
        setStatus('success');
        setMessage(res.message);
      })
      .catch((err) => {
        setStatus('error');
        setMessage(err instanceof Error ? err.message : 'Verification failed.');
      });
  }, [params]);

  return (
    <div style={{ minHeight: 'calc(100vh - 64px)', display: 'grid', placeItems: 'center', padding: 24 }}>
      <div className="card" style={{ maxWidth: 460, width: '100%', textAlign: 'center' }}>
        <div style={{ display: 'flex', justifyContent: 'center', marginBottom: 14 }}>
          {status === 'success' ? (
            <CheckCircle2 size={44} color="#10b981" />
          ) : status === 'error' ? (
            <XCircle size={44} color="#ef4444" />
          ) : null}
        </div>
        <h1 style={{ fontSize: '1.4rem', fontWeight: 800, marginBottom: 10 }}>
          {status === 'verifying'
            ? 'Verifying Account...'
            : status === 'success'
            ? 'Admin Account Verified'
            : 'Verification Failed'}
        </h1>
        <p style={{ color: 'var(--text-muted)', marginBottom: 22 }}>{message}</p>
        <Link to="/login" className="btn btn-primary">
          Proceed to Login
        </Link>
      </div>
    </div>
  );
}
