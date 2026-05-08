// src/api/authApi.js
import api from "./axios";

const handleError = (error) => {
  console.error("Auth API Error:", error.response?.data || error.message);
  
  if (error.response) {
    const status = error.response.status;
    const data = error.response.data;
    
    // معالجة رسائل الخطأ المنظمة من الـ API
    if (data && data.message) {
      return Promise.reject(data.message);
    }
    
    if (data && typeof data === 'string') {
      return Promise.reject(data);
    }
    
    // معالجة حسب كود الخطأ
    switch (status) {
      case 400:
        return Promise.reject(data?.message || "Invalid request. Please check your information.");
      case 401:
        return Promise.reject(data?.message || "Invalid email or password. Please try again.");
      case 409:
        return Promise.reject(data?.message || "Email already exists. Please use a different email or login.");
      case 500:
        return Promise.reject("Server error. Please try again later.");
      default:
        return Promise.reject("An unexpected error occurred. Please try again.");
    }
  }
  
  if (error.message === "Network Error") {
    return Promise.reject("Network error. Please check your internet connection.");
  }
  
  return Promise.reject(error.message || "An error occurred");
};

// تسجيل مستخدم جديد
export const register = async (registerData) => {
  try {
    const response = await api.post("/Accounts/register", {
      name: registerData.name,
      email: registerData.email,
      password: registerData.password,
      confirmPassword: registerData.confirmPassword,
    });
    
    if (response.data?.data?.token) {
      localStorage.setItem("token", response.data.data.token);
      localStorage.setItem("user", JSON.stringify({
        id: response.data.data.id,
        email: response.data.data.email,
        name: response.data.data.name,
      }));
    }
    
    return response.data?.data || response.data;
  } catch (error) {
    return handleError(error);
  }
};

// تسجيل الدخول
export const login = async (loginData) => {
  try {
    const response = await api.post("/Accounts/login", {
      email: loginData.email,
      password: loginData.password,
    });
    
    if (response.data?.data?.token) {
      localStorage.setItem("token", response.data.data.token);
      localStorage.setItem("user", JSON.stringify({
        id: response.data.data.id,
        email: response.data.data.email,
        name: response.data.data.name,
      }));
    }
    
    return response.data?.data || response.data;
  } catch (error) {
    return handleError(error);
  }
};

// تسجيل الخروج
export const logout = async () => {
  try {
    localStorage.removeItem("token");
    localStorage.removeItem("user");
    return { success: true };
  } catch (error) {
    console.error("Logout error:", error);
    return { success: false };
  }
};

// ✅ الحصول على معلومات المستخدم الحالي
export const getCurrentUser = async () => {
  try {
    const response = await api.get("/Accounts/current-user");
    return response.data?.data || response.data;
  } catch (error) {
    return handleError(error);
  }
};

// ✅ تحديث الملف الشخصي
export const updateProfile = async (profileData) => {
  try {
    const response = await api.put("/Accounts/profile", {
      name: profileData.name,
      email: profileData.email,
      phoneNumber: profileData.phoneNumber,
      address: profileData.address,
    });
    
    // تحديث معلومات المستخدم المخزنة محلياً
    if (response.data?.data) {
      const currentUser = JSON.parse(localStorage.getItem("user") || "{}");
      const updatedUser = { ...currentUser, ...response.data.data };
      localStorage.setItem("user", JSON.stringify(updatedUser));
    }
    
    return response.data?.data || response.data;
  } catch (error) {
    return handleError(error);
  }
};

// ✅ تغيير كلمة المرور
export const changePassword = async (passwordData) => {
  try {
    const response = await api.post("/Accounts/change-password", {
      currentPassword: passwordData.currentPassword,
      newPassword: passwordData.newPassword,
      confirmNewPassword: passwordData.confirmNewPassword,
    });
    
    return response.data?.data || response.data;
  } catch (error) {
    return handleError(error);
  }
};

// ✅ طلب إعادة تعيين كلمة المرور (نسيت كلمة المرور)
export const forgotPassword = async (email) => {
  try {
    const response = await api.post("/Accounts/forgot-password", { email });
    return response.data?.data || response.data;
  } catch (error) {
    return handleError(error);
  }
};

// ✅ إعادة تعيين كلمة المرور
export const resetPassword = async (resetData) => {
  try {
    const response = await api.post("/Accounts/reset-password", {
      email: resetData.email,
      token: resetData.token,
      newPassword: resetData.newPassword,
      confirmNewPassword: resetData.confirmNewPassword,
    });
    return response.data?.data || response.data;
  } catch (error) {
    return handleError(error);
  }
};

// ✅ تأكيد البريد الإلكتروني
export const confirmEmail = async (userId, token) => {
  try {
    const response = await api.post("/Accounts/confirm-email", { userId, token });
    return response.data?.data || response.data;
  } catch (error) {
    return handleError(error);
  }
};

// ✅ إعادة إرسال تأكيد البريد الإلكتروني
export const resendConfirmationEmail = async (email) => {
  try {
    const response = await api.post("/Accounts/resend-confirmation", { email });
    return response.data?.data || response.data;
  } catch (error) {
    return handleError(error);
  }
};