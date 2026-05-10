export const validateEmail = (email) => {
  const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
  return emailRegex.test(email);
};

export const validatePassword = (password) => {
  return password && password.length >= 6;
};

export const validateName = (name) => {
  return name && name.trim().length >= 2;
};

export const validatePhone = (phone) => {
  const phoneRegex = /^\+?[\d\s-]{10,}$/;
  return phoneRegex.test(phone);
};

export const validateZipCode = (zipCode) => {
  const zipRegex = /^\d{5}(-\d{4})?$/;
  return zipRegex.test(zipCode);
};

export const validateCardNumber = (cardNumber) => {
  const cardRegex = /^\d{16}$/;
  return cardRegex.test(cardNumber.replace(/\s/g, ''));
};

export const validateExpiryDate = (expiryDate) => {
  const expiryRegex = /^(0[1-9]|1[0-2])\/([0-9]{2})$/;
  if (!expiryRegex.test(expiryDate)) return false;
  
  const [month, year] = expiryDate.split('/');
  const expiry = new Date(2000 + parseInt(year), parseInt(month), 0);
  const now = new Date();
  
  return expiry > now;
};

export const validateCVV = (cvv) => {
  const cvvRegex = /^\d{3,4}$/;
  return cvvRegex.test(cvv);
};

export const formatPrice = (price) => {
  if (price === undefined || price === null) return "0.000 OMR";
  return new Intl.NumberFormat("en-OM", {
    style: "currency",
    currency: "OMR",
    minimumFractionDigits: 3,
    maximumFractionDigits: 3,
  }).format(price);
};

export const getDiscountPercent = (originalPrice, discountedPrice) => {
  if (!originalPrice || !discountedPrice || originalPrice <= discountedPrice) return 0;
  return Math.round(((originalPrice - discountedPrice) / originalPrice) * 100);
};

export const formatDate = (dateString) => {
  if (!dateString) return "N/A";
  const date = new Date(dateString);
  return date.toLocaleDateString("en-US", {
    year: "numeric",
    month: "long",
    day: "numeric",
  });
};

export const formatDateTime = (dateString) => {
  if (!dateString) return "N/A";
  const date = new Date(dateString);
  return date.toLocaleDateString("en-US", {
    year: "numeric",
    month: "long",
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
};

export const truncateText = (text, maxLength = 100) => {
  if (!text) return "";
  if (text.length <= maxLength) return text;
  return text.substring(0, maxLength) + "...";
};

export const generateOrderNumber = () => {
  return `ORD-${Date.now()}-${Math.random().toString(36).substring(2, 6).toUpperCase()}`;
};

export const getStockStatus = (stock, isActive = true, allowPreOrder = false) => {
  if (!isActive) return { text: "Discontinued", color: "text-red-500", bgColor: "bg-red-500/10" };
  if (stock <= 0) {
    if (allowPreOrder) return { text: "Pre-Order", color: "text-blue-500", bgColor: "bg-blue-500/10" };
    return { text: "Out of Stock", color: "text-red-500", bgColor: "bg-red-500/10" };
  }
  if (stock < 10) return { text: `Only ${stock} left`, color: "text-orange-500", bgColor: "bg-orange-500/10" };
  return { text: "In Stock", color: "text-green-500", bgColor: "bg-green-500/10" };
};