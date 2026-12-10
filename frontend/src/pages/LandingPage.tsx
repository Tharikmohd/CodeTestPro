import { Link } from 'react-router-dom';
import {
  ArrowRight,
  Award,
  CheckCircle2,
  Code2,
  FileSpreadsheet,
  MailCheck,
  ShieldCheck,
  Terminal,
} from 'lucide-react';

export default function LandingPage() {
  return (
    <div style={{ paddingBottom: 64 }}>
      {/* Hero Section */}
      <section
        style={{
          padding: '72px 0 56px',
          background:
            'radial-gradient(circle at top center, rgba(99, 102, 241, 0.16), transparent 60%)',
          borderBottom: '1px solid var(--border)',
        }}
      >
        <div className="container" style={{ textAlign: 'center', maxWidth: 820 }}>
          <span className="badge badge-primary" style={{ marginBottom: 16, padding: '6px 14px' }}>
            <Terminal size={14} /> MCQ + Live Coding Assessment Platform
          </span>

          <h1
            style={{
              fontSize: 'clamp(2.1rem, 4.5vw, 3.2rem)',
              fontWeight: 800,
              lineHeight: 1.15,
              letterSpacing: '-0.03em',
              marginBottom: 18,
            }}
          >
            Evaluate Technical Skills with{' '}
            <span
              style={{
                background: 'linear-gradient(135deg, #818cf8, #22d3ee)',
                WebkitBackgroundClip: 'text',
                WebkitTextFillColor: 'transparent',
              }}
            >
              Auto-Graded
            </span>{' '}
            MCQs & Coding Tests
          </h1>

          <p
            style={{
              color: 'var(--text-muted)',
              fontSize: '1.08rem',
              maxWidth: 640,
              margin: '0 auto 30px',
            }}
          >
            CodeTestPro streamlines campus & technical assessments across{' '}
            <strong style={{ color: 'var(--text)' }}>Python, C++, and C#</strong> with passwordless
            Student Email OTP login, instant test-case validation, and one-click Excel reporting.
          </p>

          <div style={{ display: 'flex', justifyContent: 'center', gap: 14, flexWrap: 'wrap' }}>
            <Link to="/login" className="btn btn-primary" style={{ padding: '13px 28px', fontSize: '1rem' }}>
              Login to CodeTestPro
              <ArrowRight size={18} />
            </Link>
          </div>
        </div>
      </section>

      {/* Platform Highlights */}
      <section className="container" style={{ paddingTop: 48 }}>
        <div style={{ textAlign: 'center', marginBottom: 32 }}>
          <h2 style={{ fontSize: '1.65rem', fontWeight: 800, marginBottom: 8 }}>
            Built for Students & Administrators
          </h2>
          <p style={{ color: 'var(--text-muted)' }}>
            Everything needed to author, publish, take, and grade technical assessments end-to-end.
          </p>
        </div>

        <div className="grid-3">
          <div className="card">
            <span className="brand-badge" style={{ marginBottom: 14 }}>
              <MailCheck size={18} />
            </span>
            <h3 style={{ fontSize: '1.1rem', fontWeight: 700, marginBottom: 8 }}>
              Email + OTP Student Login
            </h3>
            <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem' }}>
              Students sign in with email OTP, complete their Name, Department, College, Year, and
              Batch details, and jump right into their chosen topic.
            </p>
          </div>

          <div className="card">
            <span className="brand-badge" style={{ marginBottom: 14 }}>
              <Code2 size={18} />
            </span>
            <h3 style={{ fontSize: '1.1rem', fontWeight: 700, marginBottom: 8 }}>
              Live Coding & Auto-Grading
            </h3>
            <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem' }}>
              Run custom inputs or sample test cases inside the browser for Python, C++, and C#.
              Submissions auto-validate both MCQs and hidden coding test cases.
            </p>
          </div>

          <div className="card">
            <span className="brand-badge" style={{ marginBottom: 14 }}>
              <Award size={18} />
            </span>
            <h3 style={{ fontSize: '1.1rem', fontWeight: 700, marginBottom: 8 }}>
              Instant Marks Breakdown
            </h3>
            <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem' }}>
              Students are redirected immediately after submission to a full marks report showing
              MCQ scores, coding test-case results, and overall percentage.
            </p>
          </div>

          <div className="card">
            <span className="brand-badge" style={{ marginBottom: 14 }}>
              <FileSpreadsheet size={18} />
            </span>
            <h3 style={{ fontSize: '1.1rem', fontWeight: 700, marginBottom: 8 }}>
              Manual, Excel & GSheet Import
            </h3>
            <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem' }}>
              Admins can add MCQ questions manually one-by-one or bulk-import hundreds of questions
              from an Excel (.xlsx/.csv) file or Google Sheet URL.
            </p>
          </div>

          <div className="card">
            <span className="brand-badge" style={{ marginBottom: 14 }}>
              <CheckCircle2 size={18} />
            </span>
            <h3 style={{ fontSize: '1.1rem', fontWeight: 700, marginBottom: 8 }}>
              Publish Control & Excel Export
            </h3>
            <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem' }}>
              Admins control when each topic assessment is published to students and can download
              all student details and overall marks as an Excel (.xlsx) file.
            </p>
          </div>

          <div className="card">
            <span className="brand-badge" style={{ marginBottom: 14 }}>
              <ShieldCheck size={18} />
            </span>
            <h3 style={{ fontSize: '1.1rem', fontWeight: 700, marginBottom: 8 }}>
              Role-Based Access
            </h3>
            <p style={{ color: 'var(--text-muted)', fontSize: '0.9rem' }}>
              Dedicated portals for Admins and Students secured with JWT authentication and
              structured MySQL persistence.
            </p>
          </div>
        </div>
      </section>
    </div>
  );
}
