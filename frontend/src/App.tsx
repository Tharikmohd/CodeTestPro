import React from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import Navbar from './components/Navbar';
import { AuthProvider, useAuth } from './context/AuthContext';
import AdminDashboardPage from './pages/AdminDashboardPage';
import AssessmentPage from './pages/AssessmentPage';
import LandingPage from './pages/LandingPage';
import LoginPage from './pages/LoginPage';
import MarksPage from './pages/MarksPage';
import StudentProfilePage from './pages/StudentProfilePage';
import TopicSelectionPage from './pages/TopicSelectionPage';
import VerifyAdminPage from './pages/VerifyAdminPage';

function ProtectedRoute({
  children,
  role,
  requireProfile = false,
}: {
  children: React.ReactNode;
  role?: 'Admin' | 'Student';
  requireProfile?: boolean;
}) {
  const { user, loading } = useAuth();
  if (loading) return <div className="container" style={{ paddingTop: 48 }}>Loading...</div>;
  if (!user) return <Navigate to="/login" replace />;
  if (role && user.role !== role) {
    return <Navigate to={user.role === 'Admin' ? '/admin' : '/topics'} replace />;
  }
  if (requireProfile && user.role === 'Student' && !user.isProfileComplete) {
    return <Navigate to="/profile" replace />;
  }
  return <>{children}</>;
}

function HomeRoute() {
  const { user, loading } = useAuth();
  if (loading) return null;
  if (!user) return <LandingPage />;
  if (user.role === 'Admin') return <Navigate to="/admin" replace />;
  return <Navigate to={user.isProfileComplete ? '/topics' : '/profile'} replace />;
}

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Navbar />
        <Routes>
          <Route path="/" element={<HomeRoute />} />
          <Route path="/login" element={<LoginPage />} />
          <Route path="/verify-admin" element={<VerifyAdminPage />} />
          <Route
            path="/profile"
            element={
              <ProtectedRoute role="Student">
                <StudentProfilePage />
              </ProtectedRoute>
            }
          />
          <Route
            path="/topics"
            element={
              <ProtectedRoute role="Student" requireProfile>
                <TopicSelectionPage />
              </ProtectedRoute>
            }
          />
          <Route
            path="/assessment/:slug"
            element={
              <ProtectedRoute role="Student" requireProfile>
                <AssessmentPage />
              </ProtectedRoute>
            }
          />
          <Route
            path="/marks/:id"
            element={
              <ProtectedRoute role="Student" requireProfile>
                <MarksPage />
              </ProtectedRoute>
            }
          />
          <Route
            path="/admin"
            element={
              <ProtectedRoute role="Admin">
                <AdminDashboardPage />
              </ProtectedRoute>
            }
          />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  );
}
