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
  fullWidth = false,
  icon = null,
  ...props 
}) => {
  const baseStyles = "rounded-lg font-semibold transition-all duration-300 inline-flex items-center justify-center gap-2";
  
  const variants = {
    primary: "bg-gradient-to-r from-indigo-600 to-purple-600 text-white hover:from-indigo-500 hover:to-purple-500 hover:shadow-xl shadow-lg disabled:opacity-50 disabled:cursor-not-allowed disabled:hover:scale-100",
    secondary: "border-2 border-indigo-500 text-indigo-400 hover:bg-indigo-500/10 hover:border-indigo-400",
    outline: "border border-gray-600 text-gray-300 hover:border-indigo-500 hover:text-indigo-400",
    danger: "bg-gradient-to-r from-red-600 to-pink-600 text-white hover:from-red-500 hover:to-pink-500",
    success: "bg-gradient-to-r from-green-600 to-emerald-600 text-white hover:from-green-500 hover:to-emerald-500",
  };

  const sizes = {
    sm: "px-3 py-1.5 text-sm",
    md: "px-6 py-2.5 text-base",
    lg: "px-8 py-3 text-lg",
  };

  const widthClass = fullWidth ? "w-full" : "";

  return (
    <motion.button
      whileHover={!disabled && !loading && variant === "primary" ? { scale: 1.02 } : {}}
      whileTap={!disabled && !loading && variant === "primary" ? { scale: 0.98 } : {}}
      type={type}
      onClick={onClick}
      disabled={disabled || loading}
      className={`${baseStyles} ${variants[variant]} ${sizes[size]} ${widthClass} ${className}`}
      {...props}
    >
      {loading ? (
        <div className="spinner-sm" />
      ) : (
        <>
          {icon && <span className="inline-flex">{icon}</span>}
          {children}
        </>
      )}
    </motion.button>
  );
};

export default Button;