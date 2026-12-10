import { Link, useLocation, useNavigate } from 'react-router-dom';
import { Code2, LogIn, LogOut, Shield, User } from 'lucide-react';
import { useAuth } from '../context/AuthContext';

export default function Navbar() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  const handleLogout = () => {
    logout();
    navigate('/login');
  };

  return (
    <nav className="navbar">
      <div className="container navbar-inner">
        <Link to={user ? (user.role === 'Admin' ? '/admin' : '/topics') : '/'} className="brand">
          <span className="brand-badge">
            <Code2 size={19} />
          </span>
          <span>CodeTestPro</span>
        </Link>

        {user ? (
          <div style={{ display: 'flex', alignItems: 'center', gap: 14 }}>
            <span className="badge badge-primary">
              {user.role === 'Admin' ? <Shield size={13} /> : <User size={13} />}
              {user.name || user.email}
            </span>

            {user.role === 'Student' && user.isProfileComplete && (
              <Link to="/profile" className="btn btn-secondary" style={{ padding: '7px 12px', fontSize: '0.84rem' }}>
                Profile
              </Link>
            )}

            <button
              onClick={handleLogout}
              className="btn btn-secondary"
              style={{ padding: '7px 12px', fontSize: '0.84rem' }}
            >
              <LogOut size={15} />
              Logout
            </button>
          </div>
        ) : (
          location.pathname !== '/login' && (
            <Link to="/login" className="btn btn-primary" style={{ padding: '8px 16px', fontSize: '0.88rem' }}>
              <LogIn size={15} />
              Login
            </Link>
          )
        )}
      </div>
    </nav>
  );
}
