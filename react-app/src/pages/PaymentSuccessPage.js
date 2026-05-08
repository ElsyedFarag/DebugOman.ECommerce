import React, { useEffect, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { CheckCircleIcon, XCircleIcon, ClockIcon } from "@heroicons/react/24/outline";
import toast from "react-hot-toast";
import paymentApi from "../api/paymentApi";

const PaymentSuccess = () => {
  const [searchParams] = useSearchParams();
  const [paymentStatus, setPaymentStatus] = useState("loading");
  const [orderInfo, setOrderInfo] = useState(null);
  const [errorMessage, setErrorMessage] = useState("");

  const sessionId = searchParams.get("session_id");
  const isMock = searchParams.get("mock") === "true";

  useEffect(() => {
    const verifyPayment = async () => {
      if (!sessionId) { setPaymentStatus("failed"); setErrorMessage("No payment session found"); return; }
      
      const pendingOrder = localStorage.getItem("pendingOrder");
      if (pendingOrder) setOrderInfo(JSON.parse(pendingOrder));
      
      if (isMock) { 
        setPaymentStatus("success"); 
        toast.success("Payment successful (Mock Mode)!"); 
        // ✅ لا نقوم بمسح السلة - فقط نزيل معلومات الطلب المؤقتة
        localStorage.removeItem("pendingOrder");
        // ✅ نترك cartBeforePayment كما هي أو نزيلها إذا أردت
        // localStorage.removeItem("cartBeforePayment"); // اختياري
        return; 
      }
      
      try {
        console.log("Verifying payment for session:", sessionId);
        const result = await paymentApi.verifyPayment(sessionId);
        console.log("Verification result:", result);
        
        if (result.success && result.status === "paid") { 
          setPaymentStatus("success"); 
          toast.success("Payment confirmed successfully!"); 
          // ✅ فقط نزيل معلومات الطلب المؤقتة، السلة تبقى كما هي
          localStorage.removeItem("pendingOrder");
          // localStorage.removeItem("cartBeforePayment"); // اختياري
        } 
        else if (result.status === "unpaid") { 
          setPaymentStatus("pending"); 
          toast.loading("Waiting for payment confirmation...", { duration: 5000 }); 
          setTimeout(() => { verifyPayment(); }, 5000); 
        } 
        else { 
          setPaymentStatus("failed"); 
          setErrorMessage(result.message || "Payment could not be verified"); 
        }
      } catch (error) { 
        console.error("Error verifying payment:", error); 
        setPaymentStatus("failed"); 
        setErrorMessage(error.message || "Could not verify payment status"); 
      }
    };
    
    verifyPayment();
  }, [sessionId, isMock]);

  if (paymentStatus === "loading") {
    return (<div className="max-w-2xl mx-auto px-4 py-16 text-center"><div className="animate-spin rounded-full h-16 w-16 border-b-2 border-indigo-500 mx-auto mb-4"></div><h2 className="text-2xl font-bold mb-4">Verifying Payment...</h2><p className="text-gray-400">Please wait while we confirm your payment.</p></div>);
  }
  
  if (paymentStatus === "success") {
    return (<div className="max-w-2xl mx-auto px-4 py-16 text-center"><CheckCircleIcon className="h-24 w-24 text-green-500 mx-auto mb-4" /><h1 className="text-3xl font-bold mb-4 text-green-500">Payment Successful!</h1><p className="text-gray-400 mb-8">Thank you for your purchase. Your order has been confirmed.</p>
    {/* ✅ إضافة رسالة توضيحية أن السلة لم يتم مسحها */}
    <div className="bg-blue-500/10 border border-blue-500/30 rounded-lg p-4 mb-8">
      <p className="text-blue-400 text-sm">ℹ️ Your cart items have been preserved. You can continue shopping or clear your cart manually.</p>
    </div>
    {orderInfo && (<div className="bg-gray-800 rounded-lg p-4 mb-8 text-left"><h3 className="font-semibold mb-2">Order Details:</h3><p>Order Number: <strong>{orderInfo.orderNumber}</strong></p><p className="text-sm text-gray-400 mt-2">A confirmation email has been sent to your email address.</p></div>)}
    <div className="space-x-4"><Link to="/orders" className="bg-indigo-600 hover:bg-indigo-700 text-white font-semibold py-3 px-6 rounded-lg inline-block transition-colors">View My Orders</Link><Link to="/products" className="bg-gray-700 hover:bg-gray-600 text-white font-semibold py-3 px-6 rounded-lg inline-block transition-colors">Continue Shopping</Link><Link to="/cart" className="bg-green-600 hover:bg-green-700 text-white font-semibold py-3 px-6 rounded-lg inline-block transition-colors">View Cart</Link></div></div>);
  }
  
  if (paymentStatus === "failed") {
    return (<div className="max-w-2xl mx-auto px-4 py-16 text-center"><XCircleIcon className="h-24 w-24 text-red-500 mx-auto mb-4" /><h1 className="text-3xl font-bold mb-4 text-red-500">Payment Failed</h1><p className="text-gray-400 mb-4">Your payment could not be processed.</p>{errorMessage && <p className="text-red-400 text-sm mb-8">{errorMessage}</p>}<div className="space-x-4"><button onClick={() => window.location.href = `/checkout?retry=${orderInfo?.orderId}`} className="bg-indigo-600 hover:bg-indigo-700 text-white font-semibold py-3 px-6 rounded-lg inline-block transition-colors">Try Again</button><Link to="/contact" className="bg-gray-700 hover:bg-gray-600 text-white font-semibold py-3 px-6 rounded-lg inline-block transition-colors">Contact Support</Link></div></div>);
  }
  
  return (<div className="max-w-2xl mx-auto px-4 py-16 text-center"><ClockIcon className="h-24 w-24 text-yellow-500 mx-auto mb-4" /><h1 className="text-3xl font-bold mb-4 text-yellow-500">Payment Pending</h1><p className="text-gray-400 mb-8">Your payment is being processed. You will receive a confirmation email shortly.</p><Link to="/orders" className="bg-indigo-600 hover:bg-indigo-700 text-white font-semibold py-3 px-6 rounded-lg inline-block">View Order Status</Link></div>);
};

export default PaymentSuccess;