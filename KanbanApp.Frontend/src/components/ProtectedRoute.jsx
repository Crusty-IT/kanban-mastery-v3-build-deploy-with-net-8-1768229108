import { Navigate, useLocation } from 'react-router-dom';
import { getAccessToken } from '../services/session';

export default function ProtectedRoute({ children }) {
    const location = useLocation();
    return getAccessToken() ? children : <Navigate to="/login" state={{ from: location.pathname }} />;
}