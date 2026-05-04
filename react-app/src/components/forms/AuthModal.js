import React, { useState, useEffect } from "react";
import { motion, AnimatePresence } from "framer-motion";
import { XMarkIcon, EyeIcon, EyeSlashIcon, CpuChipIcon } from "@heroicons/react/24/outline";
import { useAuth } from "../../contexts/AuthContext";
import Button from "../ui/Button";
import toast from "react-hot-toast";

const validateEmail = (email) => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email);
const validatePassword = (password) => password.length >= 6;
const validateName = (name) => name.length >= 2;

const AuthModal = ({ isOpen, onClose }) => {
  const [isLogin, setIsLogin] = useState(true);
  const [showPassword, setShowPassword] = useState(false);
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);
  const [formData, setFormData] = useState({ 
    name: "", 
    email: "", 
    password: "", 
    confirmPassword: "" 
  });
  const [errors, setErrors] = useState({});
  const [isLoading, setIsLoading] = useState(false);
  const { login, register } = useAuth();

  useEffect(() => {
    if (!isOpen) {
      setFormData({ name: "", email: "", password: "", confirmPassword: "" });
      setErrors({});
      setIsLoading(false);
    }
  }, [isOpen]);

  const validateForm = () => {
    const newErrors = {};
    
    if (!formData.email) {
      newErrors.email = "Email is required";
    } else if (!validateEmail(formData.email)) {
      newErrors.email = "Please enter a valid email address";
    }
    
    if (!formData.password) {
      newErrors.password = "Password is required";
    } else if (!validatePassword(formData.password)) {
      newErrors.password = "Password must be at least 6 characters";
    }
    
    if (!isLogin) {
      if (!formData.name) {
        newErrors.name = "Name is required";
      } else if (!validateName(formData.name)) {
        newErrors.name = "Name must be at least 2 characters";
      }
      
      if (formData.password !== formData.confirmPassword) {
        newErrors.confirmPassword = "Passwords do not match";
      }
    }
    
    setErrors(newErrors);
    return Object.keys(newErrors).length === 0;
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!validateForm()) return;
    
    setIsLoading(true);
    
    try {
      if (isLogin) {
        const result = await login(formData.email, formData.password);
        if (result.success) {
          toast.success("Welcome back! 🎉");
          onClose();
        } else {
          toast.error(result.error);
        }
      } else {
        const result = await register(formData.name, formData.email, formData.password);
        if (result.success) {
          toast.success("Account created successfully! 🚀");
          onClose();
        } else {
          toast.error(result.error);
        }
      }
    } catch (error) {
      toast.error("Something went wrong. Please try again.");
    } finally {
      setIsLoading(false);
    }
  };

  const handleChange = (e) => {
    const { name, value } = e.target;
    setFormData(prev => ({ ...prev, [name]: value }));
    if (errors[name]) {
      setErrors(prev => ({ ...prev, [name]: "" }));
    }
  };

  return (
    <AnimatePresence>
      {isOpen && (
        <>
          <motion.div
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            onClick={onClose}
            className="fixed inset-0 bg-black/80 backdrop-blur-md z-50"
          />
          
          <div className="fixed inset-0 z-50 overflow-y-auto">
            <div className="flex min-h-full items-center justify-center p-4">
              <motion.div
                initial={{ opacity: 0, scale: 0.95, y: 30 }}
                animate={{ opacity: 1, scale: 1, y: 0 }}
                exit={{ opacity: 0, scale: 0.95, y: 30 }}
                className="relative w-full max-w-md"
              >
                <div className="relative overflow-hidden rounded-2xl shadow-2xl bg-gradient-to-br from-gray-900 via-gray-800 to-gray-900">
                  <div className="absolute top-0 left-0 w-full h-1 bg-gradient-to-r from-indigo-500 via-purple-500 to-pink-500"></div>
                  
                  <button 
                    onClick={onClose} 
                    className="absolute top-4 right-4 text-gray-400 hover:text-white transition-all z-10 p-1 rounded-lg hover:bg-gray-700"
                  >
                    <XMarkIcon className="h-6 w-6" />
                  </button>
                  
                  <div className="relative p-6 md:p-8">
                    <div className="text-center mb-6">
                      <div className="inline-flex p-3 bg-gradient-to-r from-indigo-600 to-purple-600 rounded-2xl mb-4 shadow-lg">
                        <CpuChipIcon className="h-8 w-8 text-white" />
                      </div>
                      <h2 className="text-3xl font-bold gradient-text mb-2">
                        {isLogin ? "Welcome Back" : "Join the Future"}
                      </h2>
                      <p className="text-gray-400 text-sm">
                        {isLogin ? "Sign in to your account" : "Create your account to get started"}
                      </p>
                    </div>

                    <form onSubmit={handleSubmit} className="space-y-4">
                      {!isLogin && (
                        <div>
                          <input
                            type="text"
                            name="name"
                            placeholder="Full Name"
                            value={formData.name}
                            onChange={handleChange}
                            className={`input-field ${errors.name ? "border-red-500" : ""}`}
                            autoComplete="name"
                          />
                          {errors.name && (
                            <p className="text-red-500 text-xs mt-1 animate-fade-in">{errors.name}</p>
                          )}
                        </div>
                      )}

                      <div>
                        <input
                          type="email"
                          name="email"
                          placeholder="Email Address"
                          value={formData.email}
                          onChange={handleChange}
                          className={`input-field ${errors.email ? "border-red-500" : ""}`}
                          autoComplete="email"
                        />
                        {errors.email && (
                          <p className="text-red-500 text-xs mt-1 animate-fade-in">{errors.email}</p>
                        )}
                      </div>

                      <div className="relative">
                        <input
                          type={showPassword ? "text" : "password"}
                          name="password"
                          placeholder="Password"
                          value={formData.password}
                          onChange={handleChange}
                          className={`input-field ${errors.password ? "border-red-500" : ""} pr-10`}
                          autoComplete={isLogin ? "current-password" : "new-password"}
                        />
                        <button
                          type="button"
                          onClick={() => setShowPassword(!showPassword)}
                          className="absolute right-3 top-1/2 transform -translate-y-1/2 text-gray-400 hover:text-gray-300 transition-colors"
                        >
                          {showPassword ? <EyeSlashIcon className="h-5 w-5" /> : <EyeIcon className="h-5 w-5" />}
                        </button>
                        {errors.password && (
                          <p className="text-red-500 text-xs mt-1 animate-fade-in">{errors.password}</p>
                        )}
                      </div>

                      {!isLogin && (
                        <div className="relative">
                          <input
                            type={showConfirmPassword ? "text" : "password"}
                            name="confirmPassword"
                            placeholder="Confirm Password"
                            value={formData.confirmPassword}
                            onChange={handleChange}
                            className={`input-field ${errors.confirmPassword ? "border-red-500" : ""} pr-10`}
                            autoComplete="new-password"
                          />
                          <button
                            type="button"
                            onClick={() => setShowConfirmPassword(!showConfirmPassword)}
                            className="absolute right-3 top-1/2 transform -translate-y-1/2 text-gray-400 hover:text-gray-300 transition-colors"
                          >
                            {showConfirmPassword ? <EyeSlashIcon className="h-5 w-5" /> : <EyeIcon className="h-5 w-5" />}
                          </button>
                          {errors.confirmPassword && (
                            <p className="text-red-500 text-xs mt-1 animate-fade-in">{errors.confirmPassword}</p>
                          )}
                        </div>
                      )}

                      <Button
                        type="submit"
                        variant="primary"
                        size="lg"
                        loading={isLoading}
                        disabled={isLoading}
                        className="w-full"
                      >
                        {isLogin ? "Sign In" : "Create Account"}
                      </Button>
                    </form>

                    <div className="mt-6 text-center">
                      <p className="text-gray-400 text-sm">
                        {isLogin ? "New user? " : "Already have an account? "}
                        <button 
                          onClick={() => {
                            setIsLogin(!isLogin);
                            setErrors({});
                          }} 
                          className="text-indigo-400 hover:text-indigo-300 font-semibold transition-colors"
                        >
                          {isLogin ? "Create Account" : "Sign In"}
                        </button>
                      </p>
                      <div className="mt-4 pt-4 border-t border-gray-700">
                        <p className="text-xs text-gray-500">
                          🔐 Demo: Use any email & password to login
                        </p>
                      </div>
                    </div>
                  </div>
                </div>
              </motion.div>
            </div>
          </div>
        </>
      )}
    </AnimatePresence>
  );
};

export default AuthModal;