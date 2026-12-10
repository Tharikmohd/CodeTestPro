import React, { useEffect, useState } from 'react';
import {
  Code2,
  Download,
  Eye,
  EyeOff,
  FileSpreadsheet,
  FileUp,
  Globe,
  Link2,
  Mail,
  Pencil,
  Plus,
  Search,
  Send,
  Trash2,
  Users,
} from 'lucide-react';
import { apiFetch, downloadProtectedFile } from '../api/client';

interface AdminTopic {
  id: number;
  name: string;
  slug: string;
  languageKey: string;
  description: string;
  durationMinutes: number;
  isPublished: boolean;
  mcqCount: number;
  codingCount: number;
}

interface StudentRow {
  id: number;
  email: string;
  name?: string;
  dept?: string;
  college?: string;
  year?: string;
  batch?: string;
  isProfileComplete: boolean;
  createdAt: string;
  submissionsCount: number;
}

interface McqRow {
  id: number;
  topicId: number;
  questionText: string;
  optionA: string;
  optionB: string;
  optionC: string;
  optionD: string;
  correctOption: string;
  marks: number;
}

interface TestCaseRow {
  id: number;
  input: string;
  expectedOutput: string;
  isSample: boolean;
}

interface CodingRow {
  id: number;
  title: string;
  description: string;
  starterCode: string;
  marks: number;
  testCases: TestCaseRow[];
}

interface MarkRow {
  id: number;
  studentName: string;
  email: string;
  dept: string;
  college: string;
  year: string;
  batch: string;
  topicName: string;
  mcqScore: number;
  mcqTotal: number;
  codingScore: number;
  codingTotal: number;
  totalScore: number;
  maxScore: number;
  percentage: number;
  submittedAt: string;
}

export default function AdminDashboardPage() {
  const [tab, setTab] = useState<'tests' | 'students' | 'mcq' | 'coding' | 'marks' | 'smtp'>('tests');
  const [topics, setTopics] = useState<AdminTopic[]>([]);
  const [selectedTopicId, setSelectedTopicId] = useState<number>(1);

  const [newTopic, setNewTopic] = useState({
    name: '',
    languageKey: 'python',
    description: '',
    durationMinutes: 45,
    isPublished: false,
  });

  const [students, setStudents] = useState<StudentRow[]>([]);
  const [studentQuery, setStudentQuery] = useState('');

  const [mcqs, setMcqs] = useState<McqRow[]>([]);
  const [codingList, setCodingList] = useState<CodingRow[]>([]);
  const [marks, setMarks] = useState<MarkRow[]>([]);

  const [mcqCreationMode, setMcqCreationMode] = useState<'manual' | 'import'>('manual');
  const [mcqForm, setMcqForm] = useState({
    questionText: '',
    optionA: '',
    optionB: '',
    optionC: '',
    optionD: '',
    correctOption: 'A',
    marks: 2,
  });

  const [excelFile, setExcelFile] = useState<File | null>(null);
  const [gsheetUrl, setGsheetUrl] = useState('');

  const [codingForm, setCodingForm] = useState({
    title: '',
    description: '',
    starterCode: '',
    marks: 10,
  });
  const [testCases, setTestCases] = useState([
    { input: '', expectedOutput: '', isSample: true },
    { input: '', expectedOutput: '', isSample: false },
  ]);

  const [editingMcqId, setEditingMcqId] = useState<number | null>(null);
  const [editingCodingId, setEditingCodingId] = useState<number | null>(null);

  const [newCaseByCodingId, setNewCaseByCodingId] = useState<
    Record<number, { input: string; expectedOutput: string; isSample: boolean }>
  >({});

  const [smtpForm, setSmtpForm] = useState({
    host: '',
    port: 587,
    username: '',
    password: '',
    fromEmail: '',
    enableSsl: true,
    isConfigured: false,
  });
  const [testEmailTo, setTestEmailTo] = useState('');

  const [feedback, setFeedback] = useState<{ type: 'success' | 'error'; text: string } | null>(null);
  const [busy, setBusy] = useState(false);

  const loadTopics = async () => {
    const list = await apiFetch<AdminTopic[]>('/admin/topics');
    setTopics(list);
    if (list.length > 0 && !list.some((t) => t.id === selectedTopicId)) {
      setSelectedTopicId(list[0].id);
    }
  };

  const loadStudents = async () => {
    const list = await apiFetch<StudentRow[]>('/admin/students');
    setStudents(list);
  };

  const loadQuestions = async (topicId: number) => {
    const res = await apiFetch<{ mcqs: McqRow[]; coding: CodingRow[] }>(`/admin/questions/${topicId}`);
    setMcqs(res.mcqs);
    setCodingList(res.coding);
  };

  const loadMarks = async () => {
    const list = await apiFetch<MarkRow[]>('/admin/marks');
    setMarks(list);
  };

  const loadSmtp = async () => {
    const res = await apiFetch<{
      host: string;
      port: number;
      username: string;
      fromEmail: string;
      enableSsl: boolean;
      isConfigured: boolean;
    }>('/admin/smtp');
    setSmtpForm((prev) => ({ ...prev, ...res, password: '' }));
  };

  useEffect(() => {
    loadTopics();
    loadStudents();
    loadMarks();
    loadSmtp();
  }, []);

  useEffect(() => {
    if (selectedTopicId) {
      loadQuestions(selectedTopicId);
    }
  }, [selectedTopicId]);

  const handleCreateTopic = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setFeedback(null);
    try {
      await apiFetch('/admin/topics', {
        method: 'POST',
        body: JSON.stringify(newTopic),
      });
      setNewTopic({
        name: '',
        languageKey: 'python',
        description: '',
        durationMinutes: 45,
        isPublished: false,
      });
      setFeedback({ type: 'success', text: 'New test / question pattern created.' });
      await loadTopics();
    } catch (err: unknown) {
      setFeedback({ type: 'error', text: err instanceof Error ? err.message : 'Failed to create test' });
    } finally {
      setBusy(false);
    }
  };

  const handleDeleteTopic = async (topicId: number, name: string) => {
    if (!window.confirm(`Delete test "${name}" and all its questions?`)) return;
    setBusy(true);
    setFeedback(null);
    try {
      await apiFetch(`/admin/topics/${topicId}`, { method: 'DELETE' });
      setFeedback({ type: 'success', text: `Deleted test "${name}".` });
      await loadTopics();
    } catch (err: unknown) {
      setFeedback({ type: 'error', text: err instanceof Error ? err.message : 'Failed to delete test' });
    } finally {
      setBusy(false);
    }
  };

  const handleTogglePublish = async (topicId: number) => {
    setBusy(true);
    setFeedback(null);
    try {
      const res = await apiFetch<{ message: string }>(`/admin/topics/${topicId}/publish`, {
        method: 'PATCH',
      });
      setFeedback({ type: 'success', text: res.message });
      await loadTopics();
    } catch (err: unknown) {
      setFeedback({ type: 'error', text: err instanceof Error ? err.message : 'Failed to update publish status' });
    } finally {
      setBusy(false);
    }
  };

  const handleCreateMcq = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setFeedback(null);
    try {
      if (editingMcqId !== null) {
        await apiFetch(`/admin/mcq/${editingMcqId}`, {
          method: 'PUT',
          body: JSON.stringify(mcqForm),
        });
        setFeedback({ type: 'success', text: 'MCQ updated successfully.' });
        setEditingMcqId(null);
      } else {
        await apiFetch('/admin/mcq', {
          method: 'POST',
          body: JSON.stringify({ ...mcqForm, topicId: selectedTopicId }),
        });
        setFeedback({ type: 'success', text: 'MCQ created successfully.' });
      }
      setMcqForm({
        questionText: '',
        optionA: '',
        optionB: '',
        optionC: '',
        optionD: '',
        correctOption: 'A',
        marks: 2,
      });
      await Promise.all([loadQuestions(selectedTopicId), loadTopics()]);
    } catch (err: unknown) {
      setFeedback({ type: 'error', text: err instanceof Error ? err.message : 'Failed to create MCQ' });
    } finally {
      setBusy(false);
    }
  };

  const handleExcelImport = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!excelFile) {
      setFeedback({ type: 'error', text: 'Please select an .xlsx or .csv file.' });
      return;
    }
    setBusy(true);
    setFeedback(null);
    try {
      const fd = new FormData();
      fd.append('topicId', String(selectedTopicId));
      fd.append('file', excelFile);

      const res = await apiFetch<{ message: string }>('/admin/mcq/import-excel', {
        method: 'POST',
        body: fd,
      });
      setExcelFile(null);
      setFeedback({ type: 'success', text: res.message });
      await Promise.all([loadQuestions(selectedTopicId), loadTopics()]);
    } catch (err: unknown) {
      setFeedback({ type: 'error', text: err instanceof Error ? err.message : 'Excel import failed' });
    } finally {
      setBusy(false);
    }
  };

  const handleGsheetImport = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setFeedback(null);
    try {
      const res = await apiFetch<{ message: string }>('/admin/mcq/import-gsheet', {
        method: 'POST',
        body: JSON.stringify({ topicId: selectedTopicId, sheetUrl: gsheetUrl }),
      });
      setGsheetUrl('');
      setFeedback({ type: 'success', text: res.message });
      await Promise.all([loadQuestions(selectedTopicId), loadTopics()]);
    } catch (err: unknown) {
      setFeedback({ type: 'error', text: err instanceof Error ? err.message : 'Google Sheet import failed' });
    } finally {
      setBusy(false);
    }
  };

  const handleDeleteMcq = async (id: number) => {
    await apiFetch(`/admin/mcq/${id}`, { method: 'DELETE' });
    await Promise.all([loadQuestions(selectedTopicId), loadTopics()]);
  };

  const handleDeleteAllMcqs = async () => {
    if (!window.confirm(`Delete ALL ${mcqs.length} MCQ questions in this test?`)) return;
    setBusy(true);
    setFeedback(null);
    try {
      const res = await apiFetch<{ message: string }>(`/admin/mcq/topic/${selectedTopicId}`, {
        method: 'DELETE',
      });
      setFeedback({ type: 'success', text: res.message });
      await Promise.all([loadQuestions(selectedTopicId), loadTopics()]);
    } finally {
      setBusy(false);
    }
  };

  const handleCreateCoding = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setFeedback(null);
    try {
      if (editingCodingId !== null) {
        await apiFetch(`/admin/coding/${editingCodingId}`, {
          method: 'PUT',
          body: JSON.stringify(codingForm),
        });
        setFeedback({ type: 'success', text: 'Coding question updated successfully.' });
        setEditingCodingId(null);
      } else {
        await apiFetch('/admin/coding', {
          method: 'POST',
          body: JSON.stringify({
            ...codingForm,
            topicId: selectedTopicId,
            testCases,
          }),
        });
        setFeedback({ type: 'success', text: 'Coding question created successfully.' });
      }
      setCodingForm({ title: '', description: '', starterCode: '', marks: 10 });
      setTestCases([
        { input: '', expectedOutput: '', isSample: true },
        { input: '', expectedOutput: '', isSample: false },
      ]);
      await Promise.all([loadQuestions(selectedTopicId), loadTopics()]);
    } catch (err: unknown) {
      setFeedback({ type: 'error', text: err instanceof Error ? err.message : 'Failed to create coding question' });
    } finally {
      setBusy(false);
    }
  };

  const handleDeleteCoding = async (id: number) => {
    await apiFetch(`/admin/coding/${id}`, { method: 'DELETE' });
    await Promise.all([loadQuestions(selectedTopicId), loadTopics()]);
  };

  const handleDeleteAllCoding = async () => {
    if (!window.confirm(`Delete ALL ${codingList.length} coding questions in this test?`)) return;
    setBusy(true);
    setFeedback(null);
    try {
      const res = await apiFetch<{ message: string }>(`/admin/coding/topic/${selectedTopicId}`, {
        method: 'DELETE',
      });
      setFeedback({ type: 'success', text: res.message });
      await Promise.all([loadQuestions(selectedTopicId), loadTopics()]);
    } finally {
      setBusy(false);
    }
  };

  const handleAddTestCase = async (codingId: number) => {
    const draft = newCaseByCodingId[codingId] || { input: '', expectedOutput: '', isSample: false };
    if (!draft.expectedOutput.trim()) {
      setFeedback({ type: 'error', text: 'Expected output is required for a test case.' });
      return;
    }
    await apiFetch(`/admin/coding/${codingId}/testcases`, {
      method: 'POST',
      body: JSON.stringify(draft),
    });
    setNewCaseByCodingId({
      ...newCaseByCodingId,
      [codingId]: { input: '', expectedOutput: '', isSample: false },
    });
    await loadQuestions(selectedTopicId);
  };

  const handleToggleTestCaseSample = async (testCaseId: number) => {
    await apiFetch(`/admin/testcases/${testCaseId}/toggle-sample`, { method: 'PATCH' });
    await loadQuestions(selectedTopicId);
  };

  const handleDeleteTestCase = async (testCaseId: number) => {
    await apiFetch(`/admin/testcases/${testCaseId}`, { method: 'DELETE' });
    await loadQuestions(selectedTopicId);
  };

  const handleSaveSmtp = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setFeedback(null);
    try {
      const res = await apiFetch<{ message: string }>('/admin/smtp', {
        method: 'PUT',
        body: JSON.stringify({
          host: smtpForm.host,
          port: Number(smtpForm.port),
          username: smtpForm.username,
          password: smtpForm.password,
          fromEmail: smtpForm.fromEmail,
          enableSsl: smtpForm.enableSsl,
        }),
      });
      setFeedback({ type: 'success', text: res.message });
      await loadSmtp();
    } catch (err: unknown) {
      setFeedback({ type: 'error', text: err instanceof Error ? err.message : 'Failed to save SMTP settings' });
    } finally {
      setBusy(false);
    }
  };

  const handleTestSmtp = async (e: React.FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setFeedback(null);
    try {
      const res = await apiFetch<{ message: string }>('/admin/smtp/test', {
        method: 'POST',
        body: JSON.stringify({ toEmail: testEmailTo }),
      });
      setFeedback({ type: 'success', text: res.message });
    } catch (err: unknown) {
      setFeedback({ type: 'error', text: err instanceof Error ? err.message : 'SMTP test failed' });
    } finally {
      setBusy(false);
    }
  };

  const filteredStudents = students.filter((s) => {
    const q = studentQuery.toLowerCase();
    return (
      s.email.toLowerCase().includes(q) ||
      (s.name || '').toLowerCase().includes(q) ||
      (s.dept || '').toLowerCase().includes(q) ||
      (s.college || '').toLowerCase().includes(q) ||
      (s.batch || '').toLowerCase().includes(q)
    );
  });

  return (
    <div className="container" style={{ paddingTop: 28, paddingBottom: 48 }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 20, flexWrap: 'wrap', gap: 12 }}>
        <div>
          <h1 style={{ fontSize: '1.8rem', fontWeight: 800 }}>Admin Dashboard</h1>
          <p style={{ color: 'var(--text-muted)', fontSize: '0.92rem' }}>
            Create multiple test patterns per language, manage MCQs & hidden coding test cases, configure SMTP, and export marks.
          </p>
        </div>

        <button
          className="btn btn-success"
          onClick={() => downloadProtectedFile('/admin/marks/export', 'CodeTestPro_Overall_Marks.xlsx')}
        >
          <Download size={16} />
          Download Overall Marks (Excel)
        </button>
      </div>

      <div className="tabs">
        <button className={`tab-btn ${tab === 'tests' ? 'active' : ''}`} onClick={() => setTab('tests')}>
          <Globe size={16} /> Tests & Publish ({topics.length})
        </button>
        <button className={`tab-btn ${tab === 'students' ? 'active' : ''}`} onClick={() => setTab('students')}>
          <Users size={16} /> Student Details ({students.length})
        </button>
        <button className={`tab-btn ${tab === 'mcq' ? 'active' : ''}`} onClick={() => setTab('mcq')}>
          <FileSpreadsheet size={16} /> MCQs
        </button>
        <button className={`tab-btn ${tab === 'coding' ? 'active' : ''}`} onClick={() => setTab('coding')}>
          <Code2 size={16} /> Coding & Hidden Cases
        </button>
        <button className={`tab-btn ${tab === 'marks' ? 'active' : ''}`} onClick={() => setTab('marks')}>
          <Download size={16} /> Overall Marks ({marks.length})
        </button>
        <button className={`tab-btn ${tab === 'smtp' ? 'active' : ''}`} onClick={() => setTab('smtp')}>
          <Mail size={16} /> Email SMTP
        </button>
      </div>

      {feedback && (
        <div className={`alert ${feedback.type === 'success' ? 'alert-success' : 'alert-error'}`}>
          {feedback.text}
        </div>
      )}

      {/* TAB 1: TESTS & PUBLISH (MULTIPLE PATTERNS PER LANGUAGE) */}
      {tab === 'tests' && (
        <div>
          <div className="card" style={{ marginBottom: 20 }}>
            <h2 style={{ fontSize: '1.2rem', fontWeight: 700, marginBottom: 14 }}>
              Create New Assessment / Question Pattern
            </h2>
            <form onSubmit={handleCreateTopic}>
              <div className="grid-3">
                <div className="field-group">
                  <label className="field-label">Test / Pattern Name</label>
                  <input
                    required
                    placeholder="e.g. Python Loops - Set A"
                    value={newTopic.name}
                    onChange={(e) => setNewTopic({ ...newTopic, name: e.target.value })}
                  />
                </div>
                <div className="field-group">
                  <label className="field-label">Programming Language</label>
                  <select
                    value={newTopic.languageKey}
                    onChange={(e) => setNewTopic({ ...newTopic, languageKey: e.target.value })}
                  >
                    <option value="python">Python</option>
                    <option value="cpp">C++</option>
                    <option value="csharp">C#</option>
                  </select>
                </div>
                <div className="field-group">
                  <label className="field-label">Duration (Minutes)</label>
                  <input
                    type="number"
                    min={5}
                    value={newTopic.durationMinutes}
                    onChange={(e) => setNewTopic({ ...newTopic, durationMinutes: Number(e.target.value) })}
                  />
                </div>
              </div>
              <div className="field-group">
                <label className="field-label">Description</label>
                <input
                  placeholder="Topics covered in this test pattern..."
                  value={newTopic.description}
                  onChange={(e) => setNewTopic({ ...newTopic, description: e.target.value })}
                />
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 12 }}>
                <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: '0.9rem' }}>
                  <input
                    type="checkbox"
                    style={{ width: 'auto' }}
                    checked={newTopic.isPublished}
                    onChange={(e) => setNewTopic({ ...newTopic, isPublished: e.target.checked })}
                  />
                  Publish immediately to students
                </label>
                <button className="btn btn-primary" disabled={busy}>
                  <Plus size={16} /> Create Test Pattern
                </button>
              </div>
            </form>
          </div>

          <div className="grid-3">
            {topics.map((t) => (
              <div key={t.id} className="card" style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: 14 }}>
                <div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
                    <span className="badge badge-primary" style={{ textTransform: 'uppercase' }}>{t.languageKey}</span>
                    <span className={`badge ${t.isPublished ? 'badge-success' : 'badge-warning'}`}>
                      {t.isPublished ? 'Published' : 'Draft'}
                    </span>
                  </div>
                  <h3 style={{ fontSize: '1.15rem', fontWeight: 800, marginBottom: 4 }}>{t.name}</h3>
                  <p style={{ fontSize: '0.85rem', color: 'var(--text-muted)', marginBottom: 10 }}>{t.description}</p>
                  <div style={{ fontSize: '0.82rem', color: 'var(--text-muted)' }}>
                    {t.mcqCount} MCQs · {t.codingCount} Coding · {t.durationMinutes} min
                  </div>
                </div>

                <div style={{ display: 'flex', gap: 8 }}>
                  <button
                    className={`btn ${t.isPublished ? 'btn-secondary' : 'btn-primary'}`}
                    style={{ flex: 1, padding: '8px 12px', fontSize: '0.84rem' }}
                    disabled={busy}
                    onClick={() => handleTogglePublish(t.id)}
                  >
                    <Globe size={14} />
                    {t.isPublished ? 'Unpublish' : 'Publish Test'}
                  </button>
                  <button
                    className="btn btn-danger"
                    style={{ padding: '8px 10px' }}
                    title="Delete Test"
                    onClick={() => handleDeleteTopic(t.id, t.name)}
                  >
                    <Trash2 size={14} />
                  </button>
                </div>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* TAB 2: STUDENT DETAILS */}
      {tab === 'students' && (
        <div className="card">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16, gap: 12, flexWrap: 'wrap' }}>
            <h2 style={{ fontSize: '1.2rem', fontWeight: 700 }}>Registered Students</h2>
            <div style={{ position: 'relative', width: 280 }}>
              <Search size={15} style={{ position: 'absolute', left: 12, top: 13, color: 'var(--text-muted)' }} />
              <input
                placeholder="Search name, email, dept, clg..."
                value={studentQuery}
                onChange={(e) => setStudentQuery(e.target.value)}
                style={{ paddingLeft: 36 }}
              />
            </div>
          </div>

          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Name</th>
                  <th>Email</th>
                  <th>Dept</th>
                  <th>College</th>
                  <th>Year</th>
                  <th>Batch</th>
                  <th>Profile</th>
                  <th>Tests Taken</th>
                </tr>
              </thead>
              <tbody>
                {filteredStudents.length === 0 ? (
                  <tr>
                    <td colSpan={8} style={{ textAlign: 'center', color: 'var(--text-muted)' }}>
                      No students found.
                    </td>
                  </tr>
                ) : (
                  filteredStudents.map((s) => (
                    <tr key={s.id}>
                      <td><strong>{s.name || '-'}</strong></td>
                      <td>{s.email}</td>
                      <td>{s.dept || '-'}</td>
                      <td>{s.college || '-'}</td>
                      <td>{s.year || '-'}</td>
                      <td>{s.batch || '-'}</td>
                      <td>
                        <span className={`badge ${s.isProfileComplete ? 'badge-success' : 'badge-warning'}`}>
                          {s.isProfileComplete ? 'Complete' : 'Pending'}
                        </span>
                      </td>
                      <td>{s.submissionsCount}</td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* TAB 3: MCQ CREATION & DELETE ALL */}
      {tab === 'mcq' && (
        <div>
          <div className="card" style={{ marginBottom: 20 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 14, marginBottom: 18 }}>
              <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
                <label className="field-label" style={{ margin: 0 }}>Test:</label>
                <select
                  value={selectedTopicId}
                  onChange={(e) => setSelectedTopicId(Number(e.target.value))}
                  style={{ width: 260 }}
                >
                  {topics.map((t) => (
                    <option key={t.id} value={t.id}>
                      {t.name} [{t.languageKey.toUpperCase()}] ({t.mcqCount} MCQs)
                    </option>
                  ))}
                </select>
              </div>

              <div style={{ display: 'flex', gap: 10 }}>
                <button
                  className={`btn ${mcqCreationMode === 'manual' ? 'btn-primary' : 'btn-secondary'}`}
                  onClick={() => setMcqCreationMode('manual')}
                >
                  <Plus size={15} /> Option 1: Create Manually
                </button>
                <button
                  className={`btn ${mcqCreationMode === 'import' ? 'btn-primary' : 'btn-secondary'}`}
                  onClick={() => setMcqCreationMode('import')}
                >
                  <FileUp size={15} /> Option 2: Upload Excel / GSheet
                </button>
              </div>
            </div>

            {mcqCreationMode === 'manual' ? (
              <form onSubmit={handleCreateMcq}>
                <div className="field-group">
                  <label className="field-label">Question Text</label>
                  <textarea
                    rows={2}
                    required
                    placeholder="Enter MCQ question..."
                    value={mcqForm.questionText}
                    onChange={(e) => setMcqForm({ ...mcqForm, questionText: e.target.value })}
                  />
                </div>

                <div className="grid-2">
                  <div className="field-group">
                    <label className="field-label">Option A</label>
                    <input required value={mcqForm.optionA} onChange={(e) => setMcqForm({ ...mcqForm, optionA: e.target.value })} />
                  </div>
                  <div className="field-group">
                    <label className="field-label">Option B</label>
                    <input required value={mcqForm.optionB} onChange={(e) => setMcqForm({ ...mcqForm, optionB: e.target.value })} />
                  </div>
                  <div className="field-group">
                    <label className="field-label">Option C</label>
                    <input required value={mcqForm.optionC} onChange={(e) => setMcqForm({ ...mcqForm, optionC: e.target.value })} />
                  </div>
                  <div className="field-group">
                    <label className="field-label">Option D</label>
                    <input required value={mcqForm.optionD} onChange={(e) => setMcqForm({ ...mcqForm, optionD: e.target.value })} />
                  </div>
                </div>

                <div className="grid-2">
                  <div className="field-group">
                    <label className="field-label">Correct Option</label>
                    <select value={mcqForm.correctOption} onChange={(e) => setMcqForm({ ...mcqForm, correctOption: e.target.value })}>
                      <option value="A">Option A</option>
                      <option value="B">Option B</option>
                      <option value="C">Option C</option>
                      <option value="D">Option D</option>
                    </select>
                  </div>
                  <div className="field-group">
                    <label className="field-label">Marks</label>
                    <input
                      type="number"
                      min={1}
                      value={mcqForm.marks}
                      onChange={(e) => setMcqForm({ ...mcqForm, marks: Number(e.target.value) })}
                    />
                  </div>
                </div>

                <div style={{ display: 'flex', gap: 10 }}>
                  <button className="btn btn-primary" disabled={busy}>
                    <Plus size={16} /> {editingMcqId !== null ? 'Update MCQ Question' : 'Add MCQ Question'}
                  </button>
                  {editingMcqId !== null && (
                    <button
                      type="button"
                      className="btn btn-secondary"
                      onClick={() => {
                        setEditingMcqId(null);
                        setMcqForm({
                          questionText: '',
                          optionA: '',
                          optionB: '',
                          optionC: '',
                          optionD: '',
                          correctOption: 'A',
                          marks: 2,
                        });
                      }}
                    >
                      Cancel Edit
                    </button>
                  )}
                </div>
              </form>
            ) : (
              <div className="grid-2">
                <form onSubmit={handleExcelImport} style={{ padding: 16, borderRadius: 10, background: 'var(--bg-elevated)', border: '1px solid var(--border)' }}>
                  <h3 style={{ fontSize: '1.05rem', fontWeight: 700, marginBottom: 8 }}>Upload Excel (.xlsx / .csv)</h3>
                  <p style={{ fontSize: '0.84rem', color: 'var(--text-muted)', marginBottom: 14 }}>
                    Columns: <code>Question, OptionA, OptionB, OptionC, OptionD, CorrectOption, Marks</code>
                  </p>
                  <div style={{ marginBottom: 12 }}>
                    <button
                      type="button"
                      className="btn btn-secondary"
                      style={{ fontSize: '0.82rem', padding: '7px 12px' }}
                      onClick={() => downloadProtectedFile('/admin/mcq/template', 'mcq_import_template.xlsx')}
                    >
                      <Download size={14} /> Download Sample Excel Template
                    </button>
                  </div>
                  <input
                    type="file"
                    accept=".xlsx,.xlsm,.csv"
                    onChange={(e) => setExcelFile(e.target.files?.[0] || null)}
                    style={{ marginBottom: 12 }}
                  />
                  <button className="btn btn-primary" disabled={busy}>
                    <FileUp size={15} /> Upload & Import Excel
                  </button>
                </form>

                <form onSubmit={handleGsheetImport} style={{ padding: 16, borderRadius: 10, background: 'var(--bg-elevated)', border: '1px solid var(--border)' }}>
                  <h3 style={{ fontSize: '1.05rem', fontWeight: 700, marginBottom: 8 }}>Import from Google Sheet</h3>
                  <p style={{ fontSize: '0.84rem', color: 'var(--text-muted)', marginBottom: 14 }}>
                    Paste a Google Sheets link shared as <em>"Anyone with the link can view"</em> with the same columns.
                  </p>
                  <div className="field-group">
                    <label className="field-label">Google Sheet URL</label>
                    <input
                      type="url"
                      required
                      placeholder="https://docs.google.com/spreadsheets/d/..."
                      value={gsheetUrl}
                      onChange={(e) => setGsheetUrl(e.target.value)}
                    />
                  </div>
                  <button className="btn btn-primary" disabled={busy}>
                    <Link2 size={15} /> Fetch & Import GSheet
                  </button>
                </form>
              </div>
            )}
          </div>

          <div className="card">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 14 }}>
              <h2 style={{ fontSize: '1.15rem', fontWeight: 700 }}>
                Existing MCQs ({mcqs.length})
              </h2>
              {mcqs.length > 0 && (
                <button className="btn btn-danger" onClick={handleDeleteAllMcqs} disabled={busy}>
                  <Trash2 size={15} /> Delete All MCQs
                </button>
              )}
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              {mcqs.map((m, idx) => (
                <div key={m.id} style={{ padding: 14, borderRadius: 10, background: 'var(--bg-elevated)', border: '1px solid var(--border)', display: 'flex', justifyContent: 'space-between', gap: 12 }}>
                  <div>
                    <strong>Q{idx + 1}. {m.questionText}</strong>
                    <div style={{ fontSize: '0.84rem', color: 'var(--text-muted)', marginTop: 4 }}>
                      A: {m.optionA} | B: {m.optionB} | C: {m.optionC} | D: {m.optionD}
                    </div>
                    <div style={{ marginTop: 6, display: 'flex', gap: 8 }}>
                      <span className="badge badge-success">Correct: {m.correctOption}</span>
                      <span className="badge badge-primary">{m.marks} Marks</span>
                    </div>
                  </div>
                  <div style={{ display: 'flex', gap: 8 }}>
                    <button
                      className="btn btn-secondary"
                      style={{ height: 36, padding: '0 10px' }}
                      title="Edit MCQ"
                      onClick={() => {
                        setEditingMcqId(m.id);
                        setMcqCreationMode('manual');
                        setMcqForm({
                          questionText: m.questionText,
                          optionA: m.optionA,
                          optionB: m.optionB,
                          optionC: m.optionC,
                          optionD: m.optionD,
                          correctOption: m.correctOption,
                          marks: m.marks,
                        });
                        window.scrollTo({ top: 0, behavior: 'smooth' });
                      }}
                    >
                      <Pencil size={15} />
                    </button>
                    <button className="btn btn-danger" style={{ height: 36, padding: '0 10px' }} onClick={() => handleDeleteMcq(m.id)}>
                      <Trash2 size={15} />
                    </button>
                  </div>
                </div>
              ))}
            </div>
          </div>
        </div>
      )}

      {/* TAB 4: CODING QUESTIONS & HIDDEN TEST CASE MANAGER */}
      {tab === 'coding' && (
        <div>
          <div className="card" style={{ marginBottom: 20 }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 12, marginBottom: 18 }}>
              <label className="field-label" style={{ margin: 0 }}>Test:</label>
              <select
                value={selectedTopicId}
                onChange={(e) => setSelectedTopicId(Number(e.target.value))}
                style={{ width: 260 }}
              >
                {topics.map((t) => (
                  <option key={t.id} value={t.id}>
                    {t.name} [{t.languageKey.toUpperCase()}] ({t.codingCount} Coding)
                  </option>
                ))}
              </select>
            </div>

            <form onSubmit={handleCreateCoding}>
              <div className="grid-2">
                <div className="field-group">
                  <label className="field-label">Problem Title</label>
                  <input required value={codingForm.title} onChange={(e) => setCodingForm({ ...codingForm, title: e.target.value })} />
                </div>
                <div className="field-group">
                  <label className="field-label">Marks</label>
                  <input type="number" min={1} value={codingForm.marks} onChange={(e) => setCodingForm({ ...codingForm, marks: Number(e.target.value) })} />
                </div>
              </div>

              <div className="field-group">
                <label className="field-label">Problem Description</label>
                <textarea rows={3} required value={codingForm.description} onChange={(e) => setCodingForm({ ...codingForm, description: e.target.value })} />
              </div>

              <div className="field-group">
                <label className="field-label">Starter Code</label>
                <textarea rows={4} className="code-editor" value={codingForm.starterCode} onChange={(e) => setCodingForm({ ...codingForm, starterCode: e.target.value })} />
              </div>

              {editingCodingId === null && (
              <div style={{ marginBottom: 16 }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
                  <label className="field-label" style={{ margin: 0 }}>Test Cases (Sample vs Hidden)</label>
                  <button
                    type="button"
                    className="btn btn-secondary"
                    style={{ padding: '6px 12px', fontSize: '0.82rem' }}
                    onClick={() => setTestCases([...testCases, { input: '', expectedOutput: '', isSample: false }])}
                  >
                    <Plus size={14} /> Add Test Case
                  </button>
                </div>

                {testCases.map((tc, i) => (
                  <div key={i} className="grid-3" style={{ marginBottom: 10, padding: 10, background: 'var(--bg-elevated)', borderRadius: 8 }}>
                    <input
                      placeholder="Stdin Input"
                      value={tc.input}
                      onChange={(e) => {
                        const copy = [...testCases];
                        copy[i].input = e.target.value;
                        setTestCases(copy);
                      }}
                    />
                    <input
                      required
                      placeholder="Expected Stdout"
                      value={tc.expectedOutput}
                      onChange={(e) => {
                        const copy = [...testCases];
                        copy[i].expectedOutput = e.target.value;
                        setTestCases(copy);
                      }}
                    />
                    <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
                      <label style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: '0.85rem' }}>
                        <input
                          type="checkbox"
                          style={{ width: 'auto' }}
                          checked={tc.isSample}
                          onChange={(e) => {
                            const copy = [...testCases];
                            copy[i].isSample = e.target.checked;
                            setTestCases(copy);
                          }}
                        />
                        {tc.isSample ? 'Sample (Visible)' : 'Hidden'}
                      </label>
                      {testCases.length > 1 && (
                        <button
                          type="button"
                          className="btn btn-danger"
                          style={{ padding: '5px 8px' }}
                          onClick={() => setTestCases(testCases.filter((_, idx) => idx !== i))}
                        >
                          <Trash2 size={14} />
                        </button>
                      )}
                    </div>
                  </div>
                ))}
              </div>
              )}

              <div style={{ display: 'flex', gap: 10 }}>
                <button className="btn btn-primary" disabled={busy}>
                  <Plus size={16} /> {editingCodingId !== null ? 'Update Coding Question' : 'Create Coding Question'}
                </button>
                {editingCodingId !== null && (
                  <button
                    type="button"
                    className="btn btn-secondary"
                    onClick={() => {
                      setEditingCodingId(null);
                      setCodingForm({ title: '', description: '', starterCode: '', marks: 10 });
                    }}
                  >
                    Cancel Edit
                  </button>
                )}
              </div>
            </form>
          </div>

          <div className="card">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 14 }}>
              <h2 style={{ fontSize: '1.15rem', fontWeight: 700 }}>
                Existing Coding Questions & Test Cases ({codingList.length})
              </h2>
              {codingList.length > 0 && (
                <button className="btn btn-danger" onClick={handleDeleteAllCoding} disabled={busy}>
                  <Trash2 size={15} /> Delete All Coding
                </button>
              )}
            </div>

            {codingList.map((c) => {
              const draft = newCaseByCodingId[c.id] || { input: '', expectedOutput: '', isSample: false };
              return (
                <div key={c.id} style={{ padding: 16, borderRadius: 10, background: 'var(--bg-elevated)', border: '1px solid var(--border)', marginBottom: 14 }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'start', marginBottom: 10 }}>
                    <div>
                      <strong>{c.title}</strong> <span className="badge badge-warning">{c.marks} Marks</span>
                      <p style={{ fontSize: '0.86rem', color: 'var(--text-muted)', marginTop: 4 }}>{c.description}</p>
                    </div>
                    <div style={{ display: 'flex', gap: 8 }}>
                      <button
                        className="btn btn-secondary"
                        style={{ height: 36, padding: '0 10px' }}
                        title="Edit Coding Question"
                        onClick={() => {
                          setEditingCodingId(c.id);
                          setCodingForm({
                            title: c.title,
                            description: c.description,
                            starterCode: c.starterCode || '',
                            marks: c.marks,
                          });
                          window.scrollTo({ top: 0, behavior: 'smooth' });
                        }}
                      >
                        <Pencil size={15} />
                      </button>
                      <button className="btn btn-danger" style={{ height: 36, padding: '0 10px' }} onClick={() => handleDeleteCoding(c.id)}>
                        <Trash2 size={15} />
                      </button>
                    </div>
                  </div>

                  {/* Manage Sample & Hidden Test Cases */}
                  <div className="table-wrap" style={{ marginBottom: 10 }}>
                    <table>
                      <thead>
                        <tr>
                          <th>Type</th>
                          <th>Input</th>
                          <th>Expected Output</th>
                          <th>Actions</th>
                        </tr>
                      </thead>
                      <tbody>
                        {c.testCases.map((tc) => (
                          <tr key={tc.id}>
                            <td>
                              <span className={`badge ${tc.isSample ? 'badge-success' : 'badge-warning'}`}>
                                {tc.isSample ? 'Sample' : 'Hidden'}
                              </span>
                            </td>
                            <td><code>{tc.input || '(empty)'}</code></td>
                            <td><code>{tc.expectedOutput}</code></td>
                            <td style={{ display: 'flex', gap: 8 }}>
                              <button
                                className="btn btn-secondary"
                                style={{ padding: '4px 10px', fontSize: '0.78rem' }}
                                onClick={() => handleToggleTestCaseSample(tc.id)}
                              >
                                {tc.isSample ? <EyeOff size={13} /> : <Eye size={13} />}
                                {tc.isSample ? 'Make Hidden' : 'Make Sample'}
                              </button>
                              <button
                                className="btn btn-danger"
                                style={{ padding: '4px 8px' }}
                                onClick={() => handleDeleteTestCase(tc.id)}
                              >
                                <Trash2 size={13} />
                              </button>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>

                  {/* Add Test Case Inline */}
                  <div className="grid-3" style={{ gap: 8 }}>
                    <input
                      placeholder="New Input"
                      value={draft.input}
                      onChange={(e) => setNewCaseByCodingId({ ...newCaseByCodingId, [c.id]: { ...draft, input: e.target.value } })}
                    />
                    <input
                      placeholder="Expected Output"
                      value={draft.expectedOutput}
                      onChange={(e) => setNewCaseByCodingId({ ...newCaseByCodingId, [c.id]: { ...draft, expectedOutput: e.target.value } })}
                    />
                    <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
                      <label style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: '0.82rem', whiteSpace: 'nowrap' }}>
                        <input
                          type="checkbox"
                          style={{ width: 'auto' }}
                          checked={draft.isSample}
                          onChange={(e) => setNewCaseByCodingId({ ...newCaseByCodingId, [c.id]: { ...draft, isSample: e.target.checked } })}
                        />
                        Sample
                      </label>
                      <button className="btn btn-primary" style={{ padding: '7px 12px', fontSize: '0.82rem' }} onClick={() => handleAddTestCase(c.id)}>
                        <Plus size={14} /> Add Case
                      </button>
                    </div>
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      )}

      {/* TAB 5: OVERALL MARKS */}
      {tab === 'marks' && (
        <div className="card">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16, flexWrap: 'wrap', gap: 12 }}>
            <h2 style={{ fontSize: '1.2rem', fontWeight: 700 }}>Overall Student Marks</h2>
            <button
              className="btn btn-success"
              onClick={() => downloadProtectedFile('/admin/marks/export', 'CodeTestPro_Overall_Marks.xlsx')}
            >
              <Download size={16} /> Export to Excel (.xlsx)
            </button>
          </div>

          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Student</th>
                  <th>Email</th>
                  <th>Dept / Clg</th>
                  <th>Year / Batch</th>
                  <th>Topic</th>
                  <th>MCQ</th>
                  <th>Coding</th>
                  <th>Total</th>
                  <th>%</th>
                  <th>Submitted</th>
                </tr>
              </thead>
              <tbody>
                {marks.length === 0 ? (
                  <tr>
                    <td colSpan={10} style={{ textAlign: 'center', color: 'var(--text-muted)' }}>
                      No assessment submissions yet.
                    </td>
                  </tr>
                ) : (
                  marks.map((m) => (
                    <tr key={m.id}>
                      <td><strong>{m.studentName}</strong></td>
                      <td>{m.email}</td>
                      <td>{m.dept} · {m.college}</td>
                      <td>{m.year} · {m.batch}</td>
                      <td><strong>{m.topicName}</strong></td>
                      <td>{m.mcqScore}/{m.mcqTotal}</td>
                      <td>{m.codingScore}/{m.codingTotal}</td>
                      <td><strong>{m.totalScore}/{m.maxScore}</strong></td>
                      <td>
                        <span className={`badge ${m.percentage >= 50 ? 'badge-success' : 'badge-danger'}`}>
                          {m.percentage}%
                        </span>
                      </td>
                      <td style={{ color: 'var(--text-muted)' }}>{new Date(m.submittedAt).toLocaleString()}</td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* TAB 6: EMAIL SMTP CONFIGURATION */}
      {tab === 'smtp' && (
        <div className="grid-2">
          <div className="card">
            <h2 style={{ fontSize: '1.2rem', fontWeight: 700, marginBottom: 6 }}>Configure Email SMTP</h2>
            <p style={{ color: 'var(--text-muted)', fontSize: '0.86rem', marginBottom: 16 }}>
              Used to send 6-digit login OTPs to students. For Gmail, use <code>smtp.gmail.com</code>, port <code>587</code>, and an App Password.
            </p>
            <form onSubmit={handleSaveSmtp}>
              <div className="grid-2">
                <div className="field-group">
                  <label className="field-label">SMTP Host</label>
                  <input
                    required
                    placeholder="smtp.gmail.com"
                    value={smtpForm.host}
                    onChange={(e) => setSmtpForm({ ...smtpForm, host: e.target.value })}
                  />
                </div>
                <div className="field-group">
                  <label className="field-label">Port</label>
                  <input
                    type="number"
                    required
                    value={smtpForm.port}
                    onChange={(e) => setSmtpForm({ ...smtpForm, port: Number(e.target.value) })}
                  />
                </div>
              </div>
              <div className="field-group">
                <label className="field-label">SMTP Username / Email</label>
                <input
                  required
                  placeholder="your-email@gmail.com"
                  value={smtpForm.username}
                  onChange={(e) => setSmtpForm({ ...smtpForm, username: e.target.value })}
                />
              </div>
              <div className="field-group">
                <label className="field-label">SMTP Password / App Password</label>
                <input
                  type="password"
                  placeholder={smtpForm.isConfigured ? 'Leave blank to keep existing password' : 'Enter SMTP password'}
                  value={smtpForm.password}
                  onChange={(e) => setSmtpForm({ ...smtpForm, password: e.target.value })}
                />
              </div>
              <div className="field-group">
                <label className="field-label">From Email</label>
                <input
                  placeholder="noreply@yourdomain.com"
                  value={smtpForm.fromEmail}
                  onChange={(e) => setSmtpForm({ ...smtpForm, fromEmail: e.target.value })}
                />
              </div>
              <label style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 16, fontSize: '0.9rem' }}>
                <input
                  type="checkbox"
                  style={{ width: 'auto' }}
                  checked={smtpForm.enableSsl}
                  onChange={(e) => setSmtpForm({ ...smtpForm, enableSsl: e.target.checked })}
                />
                Enable SSL / TLS
              </label>
              <button className="btn btn-primary" disabled={busy}>
                Save SMTP Settings
              </button>
            </form>
          </div>

          <div className="card" style={{ alignSelf: 'start' }}>
            <h2 style={{ fontSize: '1.2rem', fontWeight: 700, marginBottom: 6 }}>Test SMTP Delivery</h2>
            <p style={{ color: 'var(--text-muted)', fontSize: '0.86rem', marginBottom: 16 }}>
              Status:{' '}
              <span className={`badge ${smtpForm.isConfigured ? 'badge-success' : 'badge-warning'}`}>
                {smtpForm.isConfigured ? 'Configured' : 'Not Configured (Dev OTP Mode)'}
              </span>
            </p>
            <form onSubmit={handleTestSmtp}>
              <div className="field-group">
                <label className="field-label">Recipient Email</label>
                <input
                  type="email"
                  required
                  placeholder="test-recipient@example.com"
                  value={testEmailTo}
                  onChange={(e) => setTestEmailTo(e.target.value)}
                />
              </div>
              <button className="btn btn-secondary" disabled={busy}>
                <Send size={15} /> Send Test Email
              </button>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
