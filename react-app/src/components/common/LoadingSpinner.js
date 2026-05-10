import React from "react";
import { motion } from "framer-motion";

const LoadingSpinner = ({ size = "md", fullScreen = false, text = "Loading..." }) => {
  const sizes = {
    sm: "w-6 h-6 border-2",
    md: "w-12 h-12 border-4",
    lg: "w-16 h-16 border-4",
  };

  const spinner = (
    <motion.div
      initial={{ opacity: 0 }}
      animate={{ opacity: 1 }}
      exit={{ opacity: 0 }}
      className="flex flex-col items-center justify-center gap-3"
    >
      <div className={`${sizes[size]} border-indigo-500/30 border-t-indigo-500 rounded-full animate-spin`} />
      {text && <p className="text-gray-400 text-sm animate-pulse">{text}</p>}
    </motion.div>
  );

  if (fullScreen) {
    return (
      <div className="fixed inset-0 bg-gray-900/80 backdrop-blur-sm flex items-center justify-center z-[99999]">
        {spinner}
      </div>
    );
  }

  return spinner;
};

export default LoadingSpinner;