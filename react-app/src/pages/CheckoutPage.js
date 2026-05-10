import React, { useState, useEffect } from "react";
import { useNavigate } from "react-router-dom";
import { useCart } from "../contexts/CartContext";
import { useAuth } from "../contexts/AuthContext";
import { formatPrice, validateEmail, validatePhone, validateZipCode } from "../utils/validators";
import toast from "react-hot-toast";
import { ShieldCheckIcon, TruckIcon, LockClosedIcon, UserIcon, CubeIcon } from "@heroicons/react/24/outline";
import paymentApi from "../api/paymentApi";
import orderApi from "../api/orderApi";

const CheckoutPage = () => {
  const navigate = useNavigate();
  const { cart, cartTotal, cartCount } = useCart();
  const { user, isAuthenticated } = useAuth();
  const [isProcessing, setIsProcessing] = useState(false);
  const [formData, setFormData] = useState({ 
    firstName: "", lastName: "", email: "", phone: "", 
    address: "", city: "", state: "", zipCode: "",
    shippingMethod: "standard" // ✅ إضافة طريقة الشحن الافتراضية
  });
  const [errors, setErrors] = useState({});

  // ✅ تعريف خيارات الشحن
  const shippingOptions = [
    { 
      id: "standard", 
      name: "Standard Shipping", 
      price: 0, 
      days: "5-7 business days",
      description: "Free standard delivery"
    },
    { 
      id: "express", 
      name: "Express Shipping", 
      price: 5.00, 
      days: "2-3 business days",
      description: "Faster delivery with tracking"
    },
    { 
      id: "overnight", 
      name: "Overnight Shipping", 
      price: 15.00, 
      days: "1-2 business days",
      description: "Next day delivery for orders before 2 PM"
    }
  ];

  // ✅ حساب إجمالي الشحن
  const getShippingCost = () => {
    const selectedOption = shippingOptions.find(opt => opt.id === formData.shippingMethod);
    return selectedOption ? selectedOption.price : 0;
  };

  // ✅ حساب المجموع الكلي (المنتجات + الشحن)
  const getTotalWithShipping = () => {
    return cartTotal + getShippingCost();
  };

  useEffect(() => { 
    if (cart.items.length === 0 && !isProcessing) navigate("/cart"); 
  }, [cart.items.length, navigate, isProcessing]);
  
  useEffect(() => { 
    if (isAuthenticated && user) {
      setFormData(prev => ({ 
        ...prev, 
        firstName: user.firstName || user.name?.split(' ')[0] || "", 
        lastName: user.lastName || user.name?.split(' ')[1] || "", 
        email: user.email || "", 
        phone: user.phoneNumber || user.phone || "" 
      }));
    }
  }, [isAuthenticated, user]);

  const validateForm = () => {
    const newErrors = {};
    if (!formData.firstName) newErrors.firstName = "First name is required";
    if (!formData.lastName) newErrors.lastName = "Last name is required";
    if (!formData.email) newErrors.email = "Email is required";
    else if (!validateEmail(formData.email)) newErrors.email = "Valid email is required";
    if (!formData.phone) newErrors.phone = "Phone number is required";
    else if (!validatePhone(formData.phone)) newErrors.phone = "Valid phone number is required";
    if (!formData.address) newErrors.address = "Address is required";
    if (!formData.city) newErrors.city = "City is required";
    if (!formData.state) newErrors.state = "State is required";
    if (!formData.zipCode) newErrors.zipCode = "ZIP code is required";
    else if (!validateZipCode(formData.zipCode)) newErrors.zipCode = "Valid ZIP code is required";
    if (!formData.shippingMethod) newErrors.shippingMethod = "Please select a shipping method";
    setErrors(newErrors);
    return Object.keys(newErrors).length === 0;
  };

  const handleChange = (e) => { 
    const { name, value } = e.target; 
    setFormData(prev => ({ ...prev, [name]: value })); 
    if (errors[name]) setErrors(prev => ({ ...prev, [name]: "" })); 
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!validateForm()) return;
    setIsProcessing(true);
    try {
      if (cart.items.length === 0) throw new Error("Your cart is empty");
      if (!isAuthenticated) { 
        toast.error("Please login to continue checkout"); 
        navigate("/login", { state: { from: "/checkout" } }); 
        return; 
      }
      
      console.log("Cart items with variants:", cart.items.map(item => ({
        name: item.name,
        variantName: item.variantName,
        price: item.price,
        quantity: item.quantity,
        variantId: item.variantId
      })));
      
      // ✅ إضافة shippingMethod و shippingCost إلى الطلب
      const orderRequest = { 
        customerName: `${formData.firstName} ${formData.lastName}`, 
        customerEmail: formData.email, 
        customerPhone: formData.phone, 
        shippingAddress: formData.address, 
        shippingCity: formData.city, 
        shippingState: formData.state, 
        shippingZipCode: formData.zipCode, 
        notes: `Order placed by ${formData.firstName} ${formData.lastName}`,
        paymentMethod: "Thawani",
        shippingMethod: formData.shippingMethod, // ✅ إضافة طريقة الشحن
        shippingCost: getShippingCost() // ✅ إضافة تكلفة الشحن
      };
      
      const orderResult = await orderApi.createOrderFromCart(orderRequest);
      if (!orderResult.success) throw new Error(orderResult.error || "Failed to create order");
      
      const orderId = orderResult.orderId;
      const paymentData = { 
        orderId: orderId, 
        currency: "OMR", 
        gateway: "Thawani", 
        customerName: `${formData.firstName} ${formData.lastName}`, 
        customerEmail: formData.email, 
        customerPhone: formData.phone, 
        shippingAddress: formData.address, 
        shippingCity: formData.city, 
        shippingState: formData.state, 
        shippingZipCode: formData.zipCode 
      };
      
      const paymentResult = await paymentApi.createCheckoutSession(paymentData);
      
      if (paymentResult.success && paymentResult.redirect_url) {
        localStorage.setItem("pendingOrder", JSON.stringify({ 
          orderId: orderId, 
          orderNumber: orderResult.orderNumber, 
          transactionId: paymentResult.transaction_id, 
          sessionId: paymentResult.transaction_id, 
          timestamp: Date.now() 
        }));
        
        localStorage.setItem("cartBeforePayment", JSON.stringify(cart.items));
        window.location.href = paymentResult.redirect_url;
      } else {
        throw new Error(paymentResult.error || "Failed to create payment session");
      }
    } catch (error) { 
      console.error("Payment error:", error); 
      toast.error(error.message || "Failed to process payment. Please try again."); 
      setIsProcessing(false); 
    }
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 pb-24 md:pb-8">
      <h1 className="text-3xl font-bold gradient-text mb-8">Checkout</h1>
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-8">
        <div className="lg:col-span-2">
          <form onSubmit={handleSubmit} className="space-y-6">
            {/* Personal Information */}
            <div className="bg-gray-800/50 backdrop-blur-sm rounded-xl p-6 border border-gray-700">
              <div className="flex items-center gap-2 mb-4">
                <UserIcon className="h-6 w-6 text-indigo-400" />
                <h2 className="text-xl font-semibold text-white">Personal Information</h2>
                {isAuthenticated && <span className="ml-auto text-xs text-green-400 bg-green-400/10 px-2 py-1 rounded">✓ Account detected</span>}
              </div>
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <input type="text" name="firstName" placeholder="First Name" value={formData.firstName} onChange={handleChange} 
                    className={`w-full px-4 py-2 bg-gray-700/50 border rounded-lg focus:ring-2 focus:ring-indigo-500 focus:border-transparent text-white ${errors.firstName ? "border-red-500" : "border-gray-600"}`} />
                  {errors.firstName && <p className="text-red-400 text-xs mt-1">{errors.firstName}</p>}
                </div>
                <div>
                  <input type="text" name="lastName" placeholder="Last Name" value={formData.lastName} onChange={handleChange} 
                    className={`w-full px-4 py-2 bg-gray-700/50 border rounded-lg focus:ring-2 focus:ring-indigo-500 focus:border-transparent text-white ${errors.lastName ? "border-red-500" : "border-gray-600"}`} />
                  {errors.lastName && <p className="text-red-400 text-xs mt-1">{errors.lastName}</p>}
                </div>
                <div>
                  <input type="email" name="email" placeholder="Email Address" value={formData.email} onChange={handleChange} 
                    className={`w-full px-4 py-2 bg-gray-700/50 border rounded-lg focus:ring-2 focus:ring-indigo-500 focus:border-transparent text-white ${errors.email ? "border-red-500" : "border-gray-600"}`} />
                  {errors.email && <p className="text-red-400 text-xs mt-1">{errors.email}</p>}
                </div>
                <div>
                  <input type="tel" name="phone" placeholder="Phone Number" value={formData.phone} onChange={handleChange} 
                    className={`w-full px-4 py-2 bg-gray-700/50 border rounded-lg focus:ring-2 focus:ring-indigo-500 focus:border-transparent text-white ${errors.phone ? "border-red-500" : "border-gray-600"}`} />
                  {errors.phone && <p className="text-red-400 text-xs mt-1">{errors.phone}</p>}
                </div>
              </div>
            </div>

            {/* Shipping Address */}
            <div className="bg-gray-800/50 backdrop-blur-sm rounded-xl p-6 border border-gray-700">
              <div className="flex items-center gap-2 mb-4">
                <TruckIcon className="h-6 w-6 text-indigo-400" />
                <h2 className="text-xl font-semibold text-white">Shipping Address</h2>
              </div>
              <div className="space-y-4">
                <input type="text" name="address" placeholder="Street Address" value={formData.address} onChange={handleChange} 
                  className={`w-full px-4 py-2 bg-gray-700/50 border rounded-lg focus:ring-2 focus:ring-indigo-500 focus:border-transparent text-white ${errors.address ? "border-red-500" : "border-gray-600"}`} />
                {errors.address && <p className="text-red-400 text-xs mt-1">{errors.address}</p>}
                <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                  <div>
                    <input type="text" name="city" placeholder="City" value={formData.city} onChange={handleChange} 
                      className={`w-full px-4 py-2 bg-gray-700/50 border rounded-lg focus:ring-2 focus:ring-indigo-500 focus:border-transparent text-white ${errors.city ? "border-red-500" : "border-gray-600"}`} />
                    {errors.city && <p className="text-red-400 text-xs mt-1">{errors.city}</p>}
                  </div>
                  <div>
                    <input type="text" name="state" placeholder="State" value={formData.state} onChange={handleChange} 
                      className={`w-full px-4 py-2 bg-gray-700/50 border rounded-lg focus:ring-2 focus:ring-indigo-500 focus:border-transparent text-white ${errors.state ? "border-red-500" : "border-gray-600"}`} />
                    {errors.state && <p className="text-red-400 text-xs mt-1">{errors.state}</p>}
                  </div>
                  <div>
                    <input type="text" name="zipCode" placeholder="ZIP Code" value={formData.zipCode} onChange={handleChange} 
                      className={`w-full px-4 py-2 bg-gray-700/50 border rounded-lg focus:ring-2 focus:ring-indigo-500 focus:border-transparent text-white ${errors.zipCode ? "border-red-500" : "border-gray-600"}`} />
                    {errors.zipCode && <p className="text-red-400 text-xs mt-1">{errors.zipCode}</p>}
                  </div>
                </div>
              </div>
            </div>

            {/* ✅ Shipping Method Selection */}
            <div className="bg-gray-800/50 backdrop-blur-sm rounded-xl p-6 border border-gray-700">
              <div className="flex items-center gap-2 mb-4">
                <CubeIcon className="h-6 w-6 text-indigo-400" />
                <h2 className="text-xl font-semibold text-white">Shipping Method</h2>
              </div>
              <div className="space-y-3">
                {shippingOptions.map((option) => (
                  <label
                    key={option.id}
                    className={`flex items-center justify-between p-4 rounded-lg border-2 cursor-pointer transition-all ${
                      formData.shippingMethod === option.id
                        ? "border-indigo-500 bg-indigo-500/10"
                        : "border-gray-600 hover:border-gray-500"
                    }`}
                  >
                    <div className="flex items-center gap-3 flex-1">
                      <input
                        type="radio"
                        name="shippingMethod"
                        value={option.id}
                        checked={formData.shippingMethod === option.id}
                        onChange={handleChange}
                        className="h-4 w-4 text-indigo-600 focus:ring-indigo-500 border-gray-600"
                      />
                      <div className="flex-1">
                        <div className="flex items-center justify-between">
                          <span className="font-medium text-white">{option.name}</span>
                          <span className="text-indigo-400 font-semibold">
                            {option.price === 0 ? "FREE" : formatPrice(option.price)}
                          </span>
                        </div>
                        <p className="text-sm text-gray-400">{option.description}</p>
                        <p className="text-xs text-gray-500">Estimated delivery: {option.days}</p>
                      </div>
                    </div>
                  </label>
                ))}
                {errors.shippingMethod && (
                  <p className="text-red-400 text-xs mt-1">{errors.shippingMethod}</p>
                )}
              </div>
            </div>

            {/* Payment Section */}
            <div className="bg-gradient-to-r from-indigo-600/10 to-purple-600/10 backdrop-blur-sm rounded-xl p-6 border border-indigo-500/30">
              <div className="flex items-center gap-2 mb-4">
                <LockClosedIcon className="h-6 w-6 text-indigo-400" />
                <h2 className="text-xl font-semibold text-white">Secure Payment</h2>
              </div>
              <div className="space-y-3">
                <p className="text-gray-300">You will be redirected to Thawani secure payment gateway to complete your transaction.</p>
                <div className="flex items-center gap-4 text-sm text-gray-400">
                  <span className="flex items-center gap-1"><ShieldCheckIcon className="h-4 w-4" />SSL Secure</span>
                  <span>•</span>
                  <span>Visa/Mastercard Accepted</span>
                  <span>•</span>
                  <span>3D Secure</span>
                </div>
              </div>
            </div>

            <button type="submit" disabled={isProcessing} 
              className="w-full bg-gradient-to-r from-indigo-600 to-purple-600 hover:from-indigo-700 hover:to-purple-700 text-white font-semibold py-3 px-6 rounded-lg transition-all duration-200 transform hover:scale-[1.02] disabled:opacity-50 disabled:cursor-not-allowed disabled:transform-none">
              {isProcessing ? (
                <span className="flex items-center justify-center gap-2">
                  <svg className="animate-spin h-5 w-5 text-white" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
                    <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4"></circle>
                    <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
                  </svg>
                  Processing...
                </span>
              ) : `Pay ${formatPrice(getTotalWithShipping())}`}
            </button>
            <p className="text-center text-xs text-gray-500">By placing your order, you agree to our Terms of Service and Privacy Policy.</p>
          </form>
        </div>

        {/* Order Summary */}
        <div className="lg:col-span-1">
          <div className="bg-gray-800/50 backdrop-blur-sm rounded-xl p-6 sticky top-24 border border-gray-700">
            <h2 className="text-xl font-bold text-white mb-4">Order Summary</h2>
            <div className="space-y-3 max-h-64 overflow-y-auto mb-4 custom-scrollbar">
              {cart.items.map((item) => {
                const finalPrice = item.price;
                const finalTotal = finalPrice * item.quantity;
                return (
                  <div key={`${item.productId}_${item.variantId || 0}`} className="flex flex-col text-sm border-b border-gray-700/50 pb-2">
                    <div className="flex justify-between">
                      <span className="text-gray-300 truncate">
                        {item.name} {item.variantName && `(${item.variantName})`} x{item.quantity}
                      </span>
                      <div className="text-right">
                        <span className="font-semibold text-white">{formatPrice(finalTotal)}</span>
                      </div>
                    </div>
                  </div>
                );
              })}
            </div>
            <div className="border-t border-gray-700 pt-3 space-y-2">
              <div className="flex justify-between text-sm">
                <span className="text-gray-400">Subtotal</span>
                <span className="text-white">{formatPrice(cartTotal)}</span>
              </div>
              <div className="flex justify-between text-sm">
                <span className="text-gray-400">Shipping</span>
                <span className="text-white">
                  {getShippingCost() === 0 ? "FREE" : formatPrice(getShippingCost())}
                </span>
              </div>
              <div className="flex justify-between font-bold text-lg pt-2">
                <span className="text-white">Total</span>
                <span className="text-indigo-400">{formatPrice(getTotalWithShipping())}</span>
              </div>
            </div>
            <div className="mt-4 text-center text-xs text-gray-500">
              <p>Items: {cartCount}</p>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};

export default CheckoutPage;