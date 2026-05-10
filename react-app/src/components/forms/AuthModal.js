import React, { useState, useEffect } from "react";
import { motion, AnimatePresence } from "framer-motion";
import { XMarkIcon, EyeIcon, EyeSlashIcon, CpuChipIcon } from "@heroicons/react/24/outline";
import { useAuth } from "../../contexts/AuthContext";
import Button from "../ui/Button";
import { validateEmail, validatePassword, validateName } from "../../utils/validators";

const AuthModal = ({ isOpen, onClose, onSuccess, defaultMode = "login" }) => {
  const [isLogin, setIsLogin] = useState(defaultMode === "login");
  const [showPassword, setShowPassword] = useState(false);
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);
  const [formData, setFormData] = useState({ 
    name: "", 
    email: "", 
    password: "", 
    confirmPassword: "" 
  });
  const [errors, setErrors] = useState({});
  const [serverError, setServerError] = useState(null);
  const [successMessage, setSuccessMessage] = useState(null);
  const [isLoading, setIsLoading] = useState(false);
  const { login, register } = useAuth();

  useEffect(() => {
    if (!isOpen) {
      setFormData({ name: "", email: "", password: "", confirmPassword: "" });
      setErrors({});
      setServerError(null);
      setSuccessMessage(null);
      setIsLoading(false);
      setIsLogin(defaultMode === "login");
    }
  }, [isOpen, defaultMode]);

  const validateForm = () => {
    const newErrors = {};
    
    if (!formData.email) newErrors.email = "Email is required";
    else if (!validateEmail(formData.email)) newErrors.email = "Please enter a valid email address";
    
    if (!formData.password) newErrors.password = "Password is required";
    else if (!validatePassword(formData.password)) newErrors.password = "Password must be at least 6 characters";
    
    if (!isLogin) {
      if (!formData.name) newErrors.name = "Name is required";
      else if (!validateName(formData.name)) newErrors.name = "Name must be at least 2 characters";
      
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
    setServerError(null);
    setSuccessMessage(null);
    
    try {
      let result;
      if (isLogin) {
        result = await login(formData.email, formData.password);
      } else {
        result = await register(formData.name, formData.email, formData.password, formData.confirmPassword);
      }
      
      if (result.success) {
        setSuccessMessage(isLogin ? "Login successful! Redirecting..." : "Account created successfully! Redirecting...");
        setTimeout(() => {
          onClose();
          if (onSuccess) onSuccess();
        }, 1500);
      } else {
        setServerError(result.error);
      }
    } catch (error) {
      setServerError(error.message || "Something went wrong. Please try again.");
    } finally {
      setIsLoading(false);
    }
  };

  const handleChange = (e) => {
    const { name, value } = e.target;
    setFormData(prev => ({ ...prev, [name]: value }));
    if (errors[name]) setErrors(prev => ({ ...prev, [name]: "" }));
    if (serverError) setServerError(null);
  };

  const switchMode = () => {
    setIsLogin(!isLogin);
    setFormData({ name: "", email: "", password: "", confirmPassword: "" });
    setErrors({});
    setServerError(null);
    setSuccessMessage(null);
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
            className="fixed inset-0 bg-black/80 backdrop-blur-md z-[99999]"
          />
          
          <div className="fixed inset-0 z-[99999] overflow-y-auto">
            <div className="flex min-h-full items-center justify-center p-4">
              <motion.div
                initial={{ opacity: 0, scale: 0.95, y: 30 }}
                animate={{ opacity: 1, scale: 1, y: 0 }}
                exit={{ opacity: 0, scale: 0.95, y: 30 }}
                transition={{ type: "spring", damping: 25, stiffness: 300 }}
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
                      <h2 className="text-3xl font-bold bg-gradient-to-r from-indigo-400 to-purple-400 bg-clip-text text-transparent mb-2">
                        {isLogin ? "Welcome Back" : "Join Debug IoT"}
                      </h2>
                      <p className="text-gray-400 text-sm">
                        {isLogin ? "Sign in to your account" : "Create your account to get started"}
                      </p>
                    </div>

                    <AnimatePresence>
                      {serverError && (
                        <motion.div 
                          initial={{ opacity: 0, y: -10 }} 
                          animate={{ opacity: 1, y: 0 }} 
                          exit={{ opacity: 0, y: -10 }} 
                          className="mb-4 p-3 bg-red-500/20 border border-red-500/50 rounded-lg"
                        >
                          <p className="text-red-400 text-sm">{serverError}</p>
                        </motion.div>
                      )}
                    </AnimatePresence>

                    <AnimatePresence>
                      {successMessage && (
                        <motion.div 
                          initial={{ opacity: 0, y: -10 }} 
                          animate={{ opacity: 1, y: 0 }} 
                          exit={{ opacity: 0, y: -10 }} 
                          className="mb-4 p-3 bg-green-500/20 border border-green-500/50 rounded-lg"
                        >
                          <p className="text-green-400 text-sm">{successMessage}</p>
                        </motion.div>
                      )}
                    </AnimatePresence>

                    <form onSubmit={handleSubmit} className="space-y-4">
                      {!isLogin && (
                        <div>
                          <input
                            type="text"
                            name="name"
                            placeholder="Full Name"
                            value={formData.name}
                            onChange={handleChange}
                            className={`w-full px-4 py-2 bg-gray-700 border rounded-lg text-white focus:ring-2 focus:ring-indigo-500 focus:border-transparent ${
                              errors.name ? "border-red-500" : "border-gray-600"
                            }`}
                            disabled={isLoading}
                          />
                          {errors.name && <p className="text-red-500 text-xs mt-1">{errors.name}</p>}
                        </div>
                      )}

                      <div>
                        <input
                          type="email"
                          name="email"
                          placeholder="Email Address"
                          value={formData.email}
                          onChange={handleChange}
                          className={`w-full px-4 py-2 bg-gray-700 border rounded-lg text-white focus:ring-2 focus:ring-indigo-500 focus:border-transparent ${
                            errors.email ? "border-red-500" : "border-gray-600"
                          }`}
                          disabled={isLoading}
                        />
                        {errors.email && <p className="text-red-500 text-xs mt-1">{errors.email}</p>}
                      </div>

                      <div className="relative">
                        <input
                          type={showPassword ? "text" : "password"}
                          name="password"
                          placeholder="Password"
                          value={formData.password}
                          onChange={handleChange}
                          className={`w-full px-4 py-2 bg-gray-700 border rounded-lg text-white focus:ring-2 focus:ring-indigo-500 focus:border-transparent pr-10 ${
                            errors.password ? "border-red-500" : "border-gray-600"
                          }`}
                          disabled={isLoading}
                        />
                        <button
                          type="button"
                          onClick={() => setShowPassword(!showPassword)}
                          className="absolute right-3 top-1/2 transform -translate-y-1/2 text-gray-400 hover:text-gray-300"
                        >
                          {showPassword ? <EyeSlashIcon className="h-5 w-5" /> : <EyeIcon className="h-5 w-5" />}
                        </button>
                        {errors.password && <p className="text-red-500 text-xs mt-1">{errors.password}</p>}
                      </div>

                      {!isLogin && (
                        <div className="relative">
                          <input
                            type={showConfirmPassword ? "text" : "password"}
                            name="confirmPassword"
                            placeholder="Confirm Password"
                            value={formData.confirmPassword}
                            onChange={handleChange}
                            className={`w-full px-4 py-2 bg-gray-700 border rounded-lg text-white focus:ring-2 focus:ring-indigo-500 focus:border-transparent pr-10 ${
                              errors.confirmPassword ? "border-red-500" : "border-gray-600"
                            }`}
                            disabled={isLoading}
                          />
                          <button
                            type="button"
                            onClick={() => setShowConfirmPassword(!showConfirmPassword)}
                            className="absolute right-3 top-1/2 transform -translate-y-1/2 text-gray-400 hover:text-gray-300"
                          >
                            {showConfirmPassword ? <EyeSlashIcon className="h-5 w-5" /> : <EyeIcon className="h-5 w-5" />}
                          </button>
                          {errors.confirmPassword && <p className="text-red-500 text-xs mt-1">{errors.confirmPassword}</p>}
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
                        {isLoading ? "Processing..." : (isLogin ? "Sign In" : "Create Account")}
                      </Button>
                    </form>

                    <div className="mt-6 text-center">
                      <p className="text-gray-400 text-sm">
                        {isLogin ? "New to Debug IoT? " : "Already have an account? "}
                        <button 
                          onClick={switchMode} 
                          disabled={isLoading} 
                          className="text-indigo-400 hover:text-indigo-300 font-semibold transition-colors"
                        >
                          {isLogin ? "Create Account" : "Sign In"}
                        </button>
                      </p>
                    </div>

                    {isLogin && (
                      <div className="mt-4 text-center">
                        <button 
                          className="text-xs text-gray-500 hover:text-indigo-400 transition-colors"
                          onClick={() => {
                            // Handle forgot password
                          }}
                        >
                          Forgot password?
                        </button>
                      </div>
                    )}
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