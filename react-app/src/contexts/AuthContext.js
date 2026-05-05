import React, { createContext, useContext, useState, useCallback, useMemo } from "react";
import { useLocalStorage } from "../hooks/useLocalStorage";
import { validateEmail } from "../utils/validators";

const AuthContext = createContext(null);

export const AuthProvider = ({ children }) => {
  const [user, setUser] = useLocalStorage("user", null);
  const [loading, setLoading] = useState(false);

  const login = useCallback(async (email, password) => {
    setLoading(true);
    try {
      await new Promise(resolve => setTimeout(resolve, 800));
      
      if (!email || !password) {
        return { success: false, error: "Email and password are required" };
      }
      
      if (!validateEmail(email)) {
        return { success: false, error: "Please enter a valid email address" };
      }
      
      const mockUser = { 
        id: Date.now(),
        email, 
        name: email.split("@")[0],
        avatar: `https://ui-avatars.com/api/?name=${email.split("@")[0]}&background=6366f1&color=fff`,
        createdAt: new Date().toISOString()
      };
      setUser(mockUser);
      return { success: true, user: mockUser };
    } catch (error) {
      return { success: false, error: error.message };
    } finally {
      setLoading(false);
    }
  }, [setUser]);

  const register = useCallback(async (name, email, password) => {
    setLoading(true);
    try {
      await new Promise(resolve => setTimeout(resolve, 800));
      
      if (!name || !email || !password) {
        return { success: false, error: "All fields are required" };
      }
      
      if (name.length < 2) {
        return { success: false, error: "Name must be at least 2 characters" };
      }
      
      if (!validateEmail(email)) {
        return { success: false, error: "Please enter a valid email address" };
      }
      
      if (password.length < 6) {
        return { success: false, error: "Password must be at least 6 characters" };
      }
      
      const mockUser = { 
        id: Date.now(),
        email, 
        name,
        avatar: `https://ui-avatars.com/api/?name=${encodeURIComponent(name)}&background=6366f1&color=fff`,
        createdAt: new Date().toISOString()
      };
      setUser(mockUser);
      return { success: true, user: mockUser };
    } catch (error) {
      return { success: false, error: error.message };
    } finally {
      setLoading(false);
    }
  }, [setUser]);

  const logout = useCallback(() => {
    setUser(null);
    Object.keys(localStorage).forEach(key => {
      if (key.startsWith("favorites_")) {
        localStorage.removeItem(key);
      }
    });
  }, [setUser]);

  const updateProfile = useCallback(async (data) => {
    if (!user) return { success: false, error: "Not authenticated" };
    const updatedUser = { ...user, ...data };
    setUser(updatedUser);
    return { success: true, user: updatedUser };
  }, [user, setUser]);

  const contextValue = useMemo(() => ({
    user,
    login,
    register,
    logout,
    updateProfile,
    loading,
    isAuthenticated: !!user
  }), [user, login, register, logout, updateProfile, loading]);

  return (
    <AuthContext.Provider value={contextValue}>
      {children}
    </AuthContext.Provider>
  );
};

export const useAuth = () => {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error("useAuth must be used within AuthProvider");
  }
  return context;
};