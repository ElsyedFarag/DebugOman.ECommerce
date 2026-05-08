import React, { createContext, useContext, useState, useEffect, useCallback, useMemo } from 'react';
import api from '../api/axios';
import toast from 'react-hot-toast';

const AuthContext = createContext(null);

export const useAuth = () => {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used within AuthProvider');
  }
  return context;
};

export const AuthProvider = ({ children }) => {
  const [user, setUser] = useState(null);
  const [isAuthenticated, setIsAuthenticated] = useState(false);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const loadUser = () => {
      try {
        const token = localStorage.getItem('token');
        const userStr = localStorage.getItem('user');
        
        if (token && userStr) {
          const userData = JSON.parse(userStr);
          setUser(userData);
          setIsAuthenticated(true);
          console.log("✅ User loaded from storage:", userData);
        }
      } catch (error) {
        console.error("Error loading user:", error);
        localStorage.removeItem('token');
        localStorage.removeItem('user');
      } finally {
        setLoading(false);
      }
    };
    
    loadUser();
    
    const handleLogoutEvent = () => {
      logout();
    };
    
    window.addEventListener("auth:logout", handleLogoutEvent);
    return () => window.removeEventListener("auth:logout", handleLogoutEvent);
  }, []);

  const login = useCallback(async (email, password) => {
    try {
      const response = await api.post('/Accounts/login', { email, password });
      
      if (response.data?.data?.token) {
        const userData = {
          id: response.data.data.id,
          email: response.data.data.email,
          name: response.data.data.name,
          phone: response.data.data.phoneNumber || "",
        };
        
        localStorage.setItem('token', response.data.data.token);
        localStorage.setItem('user', JSON.stringify(userData));
        
        setUser(userData);
        setIsAuthenticated(true);
        
        toast.success(`Welcome back, ${userData.name || userData.email}!`);
        return { success: true, user: userData };
      }
      
      return { success: false, error: "Invalid response from server" };
    } catch (error) {
      console.error("Login error:", error);
      const errorMessage = error.response?.data?.message || error.message || "Login failed";
      toast.error(errorMessage);
      return { success: false, error: errorMessage };
    }
  }, []);

  const register = useCallback(async (name, email, password, confirmPassword) => {
    try {
      const response = await api.post('/Accounts/register', {
        name, email, password, confirmPassword
      });
      
      if (response.data?.data?.token) {
        const userData = {
          id: response.data.data.id,
          email: response.data.data.email,
          name: response.data.data.name,
          phone: response.data.data.phoneNumber || "",
        };
        
        localStorage.setItem('token', response.data.data.token);
        localStorage.setItem('user', JSON.stringify(userData));
        
        setUser(userData);
        setIsAuthenticated(true);
        
        toast.success(`Welcome, ${userData.name}! Your account has been created.`);
        return { success: true, user: userData };
      }
      
      return { success: false, error: "Invalid response from server" };
    } catch (error) {
      console.error("Register error:", error);
      let errorMessage = "Registration failed";
      if (error.response?.data?.message) errorMessage = error.response.data.message;
      else if (error.response?.data?.errors) {
        const errors = Object.values(error.response.data.errors).flat();
        errorMessage = errors.join(", ");
      }
      toast.error(errorMessage);
      return { success: false, error: errorMessage };
    }
  }, []);

  const logout = useCallback(() => {
    localStorage.removeItem('token');
    localStorage.removeItem('user');
    setUser(null);
    setIsAuthenticated(false);
    toast.success("Logged out successfully");
  }, []);

  const updateUser = useCallback((updatedData) => {
    setUser(prev => {
      const newUser = { ...prev, ...updatedData };
      localStorage.setItem('user', JSON.stringify(newUser));
      return newUser;
    });
  }, []);

  const contextValue = useMemo(() => ({
    user, isAuthenticated, loading,
    login, register, logout, updateUser,
  }), [user, isAuthenticated, loading, login, register, logout, updateUser]);

  return (
    <AuthContext.Provider value={contextValue}>
      {children}
    </AuthContext.Provider>
  );
};