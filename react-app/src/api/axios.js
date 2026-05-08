import axios from "axios";

const api = axios.create({
  baseURL: process.env.REACT_APP_API_URL || "https://localhost:7058/api",
  headers: {
    "Content-Type": "application/json",
  },
});

// Request interceptor
api.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem("token");
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    
    // Add timing metadata for performance tracking
    config.metadata = { startTime: new Date() };
    
    return config;
  },
  (error) => Promise.reject(error)
);

// Response interceptor with improved error handling
api.interceptors.response.use(
  (response) => {
    // Log request duration for development
    if (response.config.metadata) {
      const duration = new Date() - response.config.metadata.startTime;
      console.log(`${response.config.method?.toUpperCase()} ${response.config.url} - ${duration}ms`);
    }
    return response;
  },
  async (error) => {
    const originalRequest = error.config;
    
    // Handle unauthorized access (401)
    if (error.response?.status === 401 && !originalRequest._retry) {
      originalRequest._retry = true;
      localStorage.removeItem("token");
      localStorage.removeItem("user");
      // Dispatch custom event instead of direct redirect
      window.dispatchEvent(new CustomEvent("auth:logout"));
      return Promise.reject(error);
    }
    
    // Handle network errors
    if (error.message === "Network Error") {
      console.error("🌐 Network Error - Please check your connection");
      return Promise.reject({ message: "network_error", details: "Cannot connect to server" });
    }
    
    return Promise.reject(error);
  }
);

export default api;