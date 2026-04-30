import React from "react";
import { motion } from "framer-motion";

const Button = ({ 
  children, 
  variant = "primary", 
  size = "md", 
  loading = false,
  disabled = false,
  onClick,
  className = "",
  type = "button",
  ...props 
}) => {
  const baseStyles = "rounded-lg font-semibold transition-all duration-300";
  
  const variants = {
    primary: "bg-gradient-to-r from-indigo-600 to-purple-600 text-white hover:from-indigo-500 hover:to-purple-500 hover:scale-105 hover:shadow-xl shadow-lg disabled:opacity-50 disabled:cursor-not-allowed disabled:hover:scale-100",
    secondary: "border-2 border-indigo-500 text-indigo-400 hover:bg-indigo-500/10 hover:border-indigo-400",
    outline: "border border-gray-600 text-gray-300 hover:border-indigo-500 hover:text-indigo-400",
  };

  const sizes = {
    sm: "px-3 py-1.5 text-sm",
    md: "px-6 py-2.5 text-base",
    lg: "px-8 py-3 text-lg",
  };

  return (
    <motion.button
      whileHover={!disabled && !loading && variant === "primary" ? { scale: 1.02 } : {}}
      whileTap={!disabled && !loading && variant === "primary" ? { scale: 0.98 } : {}}
      type={type}
      onClick={onClick}
      disabled={disabled || loading}
      className={`${baseStyles} ${variants[variant]} ${sizes[size]} ${className}`}
      {...props}
    >
      {loading ? (
        <div className="spinner-sm mx-auto"></div>
      ) : (
        children
      )}
    </motion.button>
  );
};

export default Button;