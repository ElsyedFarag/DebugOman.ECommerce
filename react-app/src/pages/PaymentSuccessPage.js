import React, { useEffect, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { 
  CheckCircleIcon, 
  TruckIcon, 
  ClockIcon, 
  PrinterIcon,
  ShareIcon,
  ShoppingBagIcon,
  MapPinIcon,
  EnvelopeIcon,
  PhoneIcon,
  ArrowRightIcon,
  ExclamationTriangleIcon,
  DocumentTextIcon
} from "@heroicons/react/24/outline";
import { useCart } from "../contexts/CartContext";
import { useAuth } from "../contexts/AuthContext";
import toast from "react-hot-toast";
import paymentApi from "../api/paymentApi";
import orderApi from "../api/orderApi";
import { formatPrice } from "../utils/validators";

const PaymentSuccess = () => {
  const [searchParams] = useSearchParams();
  const { clearCart } = useCart();
  const { user } = useAuth();
  const [paymentStatus, setPaymentStatus] = useState("loading");
  const [orderInfo, setOrderInfo] = useState(null);
  const [orderDetails, setOrderDetails] = useState(null);
  const [errorMessage, setErrorMessage] = useState("");
  const [retryCount, setRetryCount] = useState(0);

  // محاولة الحصول على session_id أو order_id من عدة مصادر
  const sessionId = searchParams.get("session_id") || searchParams.get("sessionId") || searchParams.get("payment_id");
  const orderIdFromUrl = searchParams.get("order_id") || searchParams.get("orderId");
  const paymentStatusParam = searchParams.get("payment_status");
  
  // الحصول على معلومات الطلب من localStorage
  const getPendingOrderFromStorage = () => {
    try {
      const pendingOrder = localStorage.getItem("pendingOrder");
      if (pendingOrder) {
        return JSON.parse(pendingOrder);
      }
      return null;
    } catch (error) {
      console.error("Error parsing pendingOrder:", error);
      return null;
    }
  };

  const pendingOrder = getPendingOrderFromStorage();

  useEffect(() => {
    const verifyAndFetchOrder = async () => {
      console.log("🔍 Starting payment verification...");
      console.log("URL params:", {
        sessionId,
        orderIdFromUrl,
        paymentStatusParam,
        allParams: Object.fromEntries(searchParams)
      });
      console.log("Pending order from storage:", pendingOrder);
      console.log("User authenticated:", user);

      // حالة 1: تم الدفع بنجاح (من بوابة Thawani)
      if (paymentStatusParam === "paid" || paymentStatusParam === "success") {
        setPaymentStatus("success");
        toast.success("Payment successful! 🎉");
        
        if (pendingOrder) {
          await fetchOrderDetails(pendingOrder.orderId);
        }
        
        // مسح السلة بعد ثانية
        setTimeout(() => {
          clearCart();
          localStorage.removeItem("pendingOrder");
          localStorage.removeItem("cartBeforePayment");
        }, 1000);
        return;
      }

      // حالة 2: لدينا session_id من URL
      if (sessionId) {
        try {
          console.log("Verifying payment with sessionId:", sessionId);
          const result = await paymentApi.verifyPayment(sessionId);
          console.log("Verification result:", result);
          
          if (result.success && result.status === "paid") {
            setPaymentStatus("success");
            toast.success("Payment confirmed successfully! 🎉");
            
            const orderId = result.orderId || pendingOrder?.orderId;
            if (orderId) {
              await fetchOrderDetails(orderId);
            }
            
            setTimeout(() => {
              clearCart();
              localStorage.removeItem("pendingOrder");
              localStorage.removeItem("cartBeforePayment");
            }, 1000);
            return;
          } else if (result.status === "pending") {
            setPaymentStatus("pending");
            toast.loading("Waiting for payment confirmation...", { duration: 5000 });
            
            if (retryCount < 3) {
              setTimeout(() => {
                setRetryCount(prev => prev + 1);
                window.location.reload();
              }, 5000);
            }
            return;
          }
        } catch (error) {
          console.error("Error verifying payment:", error);
        }
      }

      // حالة 3: لدينا order_id من URL
      if (orderIdFromUrl) {
        try {
          console.log("Checking order status with orderId:", orderIdFromUrl);
          const orderStatus = await orderApi.getOrderStatus(orderIdFromUrl);
          console.log("Order status:", orderStatus);
          
          if (orderStatus.success && orderStatus.paymentStatus === "Paid") {
            setPaymentStatus("success");
            toast.success("Order confirmed! 🎉");
            await fetchOrderDetails(orderIdFromUrl);
            
            setTimeout(() => {
              clearCart();
              localStorage.removeItem("pendingOrder");
              localStorage.removeItem("cartBeforePayment");
            }, 1000);
            return;
          }
        } catch (error) {
          console.error("Error checking order status:", error);
        }
      }

      // حالة 4: لدينا معلومات طلب في localStorage
      if (pendingOrder && !sessionId && !orderIdFromUrl) {
        console.log("Using pending order from storage");
        setPaymentStatus("success");
        toast.success("Order placed successfully! 🎉");
        await fetchOrderDetails(pendingOrder.orderId);
        
        setTimeout(() => {
          clearCart();
          localStorage.removeItem("pendingOrder");
          localStorage.removeItem("cartBeforePayment");
        }, 1000);
        return;
      }

      // حل أخير - التحقق من وجود سلة قبل الدفع
      const cartBeforePayment = localStorage.getItem("cartBeforePayment");
      if (cartBeforePayment && JSON.parse(cartBeforePayment).length > 0) {
        setPaymentStatus("success");
        toast.success("Thank you for your order! 🎉");
        
        const cartItems = JSON.parse(cartBeforePayment);
        const tempOrder = {
          orderNumber: `ORD-${Date.now()}`,
          totalAmount: cartItems.reduce((sum, item) => sum + (item.price * item.quantity), 0),
          items: cartItems,
          createdAt: new Date().toISOString()
        };
        setOrderInfo(tempOrder);
        
        setTimeout(() => {
          clearCart();
          localStorage.removeItem("pendingOrder");
          localStorage.removeItem("cartBeforePayment");
        }, 1000);
        return;
      }
      
      setPaymentStatus("failed");
      setErrorMessage("No payment session found. Please contact support if you were charged.");
    };

    const fetchOrderDetails = async (orderId) => {
      try {
        const response = await orderApi.getOrderById(orderId);
        if (response.success) {
          setOrderDetails(response.data);
          setOrderInfo({
            orderId: response.data.id,
            orderNumber: response.data.orderNumber,
            totalAmount: response.data.totalAmount,
            createdAt: response.data.createdAt
          });
        }
      } catch (error) {
        console.error("Error fetching order details:", error);
      }
    };

    if (paymentStatus === "loading") {
      verifyAndFetchOrder();
    }
  }, [sessionId, orderIdFromUrl, paymentStatusParam, pendingOrder, retryCount, clearCart, searchParams, user]);

  const handlePrintOrder = () => {
    const printWindow = window.open('', '_blank');
    printWindow.document.write(`
      <html>
        <head>
          <title>Order #${orderInfo?.orderNumber || 'N/A'}</title>
          <style>
            body { font-family: Arial, sans-serif; padding: 40px; max-width: 800px; margin: 0 auto; }
            .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #333; padding-bottom: 20px; }
            .order-info { margin-bottom: 20px; background: #f5f5f5; padding: 15px; border-radius: 8px; }
            table { width: 100%; border-collapse: collapse; margin: 20px 0; }
            th, td { border: 1px solid #ddd; padding: 10px; text-align: left; }
            th { background-color: #f2f2f2; }
            .total { text-align: right; margin-top: 20px; font-size: 18px; }
            .footer { margin-top: 40px; text-align: center; font-size: 12px; color: #666; }
          </style>
        </head>
        <body>
          <div class="header">
            <h1>Order Confirmation</h1>
            <p>Thank you for your purchase from DebugOman!</p>
          </div>
          ${document.getElementById('order-print-content')?.innerHTML || ''}
          <div class="footer">
            <p>Thank you for shopping with DebugOman!</p>
            <p>For any questions, please contact support@debugoman.com</p>
          </div>
        </body>
      </html>
    `);
    printWindow.print();
  };

  const handleShareOrder = () => {
    if (navigator.share) {
      navigator.share({
        title: `Order #${orderInfo?.orderNumber}`,
        text: `Check out my order from DebugOman`,
        url: window.location.href,
      });
    } else {
      navigator.clipboard.writeText(window.location.href);
      toast.success("Link copied to clipboard!");
    }
  };

  // حالة التحميل
  if (paymentStatus === "loading") {
    return (
      <div className="max-w-4xl mx-auto px-4 py-20 text-center">
        <div className="animate-spin rounded-full h-20 w-20 border-b-2 border-indigo-500 mx-auto mb-6"></div>
        <h2 className="text-2xl font-bold mb-3 text-white">Verifying Your Payment...</h2>
        <p className="text-gray-400">Please wait while we confirm your transaction.</p>
        <p className="text-sm text-gray-500 mt-4">This may take a few moments</p>
        {retryCount > 0 && (
          <p className="text-xs text-indigo-400 mt-2">Attempt {retryCount + 1}/4...</p>
        )}
      </div>
    );
  }

  // حالة النجاح - بدون تحويل تلقائي
  if (paymentStatus === "success") {
    const cartItems = orderDetails?.items || JSON.parse(localStorage.getItem("cartBeforePayment") || "[]");
    const subtotal = orderDetails?.subtotal || orderInfo?.totalAmount || 0;
    const shippingCost = orderDetails?.shippingCost || 0;
    const total = (subtotal + shippingCost);
    
    return (
      <div className="max-w-6xl mx-auto px-4 sm:px-6 lg:px-8 py-8 pb-24 md:pb-8">
        {/* Hero Section with Animation */}
        <div className="text-center mb-8 animate-fade-in">
          <div className="inline-flex items-center justify-center w-24 h-24 bg-green-500/20 rounded-full mb-4">
            <CheckCircleIcon className="h-14 w-14 text-green-500" />
          </div>
          <h1 className="text-3xl md:text-4xl font-bold text-white mb-3">
            Thank You For Your Order! 🎉
          </h1>
          <p className="text-gray-300 text-lg max-w-2xl mx-auto">
            Your order has been confirmed and will be processed shortly. 
            A confirmation email has been sent to your email address.
          </p>
          {orderInfo?.orderNumber && (
            <div className="mt-4 inline-flex items-center gap-2 bg-gray-800/50 rounded-full px-4 py-2">
              <DocumentTextIcon className="h-5 w-5 text-indigo-400" />
              <span className="text-sm text-gray-300">
                Order #: <span className="font-mono font-semibold text-white">{orderInfo.orderNumber}</span>
              </span>
            </div>
          )}
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          {/* Main Content - Order Details */}
          <div className="lg:col-span-2 space-y-6">
            {/* Order Information Card */}
            <div className="bg-gray-800/50 backdrop-blur-sm rounded-xl border border-gray-700 overflow-hidden">
              <div className="bg-gradient-to-r from-indigo-600/20 to-purple-600/20 px-6 py-4 border-b border-gray-700">
                <h2 className="text-xl font-semibold text-white">Order Details</h2>
              </div>
              
              <div id="order-print-content" className="p-6">
                {/* Order Status Timeline */}
                <div className="mb-8">
                  <h3 className="font-semibold text-white mb-4">Order Status</h3>
                  <div className="relative">
                    <div className="absolute inset-0 flex items-center">
                      <div className="w-full h-1 bg-gray-700 rounded"></div>
                    </div>
                    <div className="relative flex justify-between">
                      {[
                        { name: "Order Placed", status: "completed", icon: "✓" },
                        { name: "Confirmed", status: "completed", icon: "✓" },
                        { name: "Processing", status: "current", icon: "⚙️" },
                        { name: "Shipped", status: "pending", icon: "📦" },
                        { name: "Delivered", status: "pending", icon: "🏠" }
                      ].map((step, idx) => (
                        <div key={step.name} className="text-center">
                          <div className={`w-10 h-10 rounded-full flex items-center justify-center mx-auto mb-2 
                            ${step.status === 'completed' ? 'bg-green-500 text-white' : 
                              step.status === 'current' ? 'bg-indigo-500 text-white animate-pulse' : 
                              'bg-gray-700 text-gray-400'}`}>
                            <span className="text-sm">{step.icon}</span>
                          </div>
                          <p className={`text-xs font-medium ${step.status === 'current' ? 'text-indigo-400' : 'text-gray-400'}`}>
                            {step.name}
                          </p>
                        </div>
                      ))}
                    </div>
                  </div>
                </div>

                {/* Order Items */}
                <div className="space-y-3 mb-6">
                  <h3 className="font-semibold text-white flex items-center gap-2">
                    <ShoppingBagIcon className="h-5 w-5" />
                    Items Ordered ({cartItems.length})
                  </h3>
                  <div className="space-y-3">
                    {cartItems.map((item, idx) => (
                      <div key={idx} className="flex items-center justify-between py-3 border-b border-gray-700">
                        <div className="flex items-center gap-4 flex-1">
                          {item.image && (
                            <img 
                              src={item.image} 
                              alt={item.name}
                              className="w-16 h-16 object-cover rounded-lg"
                            />
                          )}
                          <div>
                            <p className="text-white font-medium">{item.productName || item.name}</p>
                            {item.variantName && (
                              <p className="text-xs text-gray-400 mt-1">Variant: {item.variantName}</p>
                            )}
                            <p className="text-xs text-gray-500 mt-1">Quantity: {item.quantity}</p>
                          </div>
                        </div>
                        <p className="text-white font-semibold">
                          {formatPrice((item.unitPrice || item.price) * item.quantity)}
                        </p>
                      </div>
                    ))}
                  </div>
                </div>

                {/* Order Summary */}
                <div className="border-t border-gray-700 pt-4">
                  <div className="space-y-2">
                    <div className="flex justify-between text-sm">
                      <span className="text-gray-400">Subtotal</span>
                      <span className="text-white">{formatPrice(subtotal)}</span>
                    </div>
                    <div className="flex justify-between text-sm">
                      <span className="text-gray-400">Shipping Cost</span>
                      <span className="text-white">{shippingCost === 0 ? 'FREE' : formatPrice(shippingCost)}</span>
                    </div>
                    <div className="flex justify-between text-sm">
                      <span className="text-gray-400">Tax</span>
                      <span className="text-white">{formatPrice(orderDetails?.tax || 0)}</span>
                    </div>
                    <div className="flex justify-between text-lg font-bold pt-2 border-t border-gray-700">
                      <span className="text-white">Total Amount</span>
                      <span className="text-indigo-400 text-xl">{formatPrice(total)}</span>
                    </div>
                  </div>
                </div>
              </div>
            </div>

            {/* Shipping Information */}
            {(orderDetails || pendingOrder) && (
              <div className="bg-gray-800/50 backdrop-blur-sm rounded-xl p-6 border border-gray-700">
                <h3 className="font-semibold text-white flex items-center gap-2 mb-4">
                  <TruckIcon className="h-5 w-5" />
                  Shipping Information
                </h3>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                  <div>
                    <p className="text-xs text-gray-500 mb-1">Shipping Address</p>
                    <div className="flex items-start gap-2">
                      <MapPinIcon className="h-4 w-4 text-indigo-400 mt-0.5" />
                      <p className="text-white text-sm">
                        {orderDetails?.shippingAddress || pendingOrder?.shippingAddress || 'Address will be updated soon'}
                      </p>
                    </div>
                  </div>
                  <div>
                    <p className="text-xs text-gray-500 mb-1">Shipping Method</p>
                    <p className="text-white text-sm capitalize">
                      {orderDetails?.shippingMethod || pendingOrder?.shippingMethod || 'Standard Shipping'}
                    </p>
                  </div>
                  <div>
                    <p className="text-xs text-gray-500 mb-1">Estimated Delivery</p>
                    <p className="text-white text-sm">
                      {new Date(Date.now() + 5 * 24 * 60 * 60 * 1000).toLocaleDateString('en-US', {
                        weekday: 'long',
                        year: 'numeric',
                        month: 'long',
                        day: 'numeric'
                      })}
                    </p>
                  </div>
                  <div>
                    <p className="text-xs text-gray-500 mb-1">Tracking Number</p>
                    <p className="text-white text-sm">Will be provided within 24 hours</p>
                  </div>
                </div>
              </div>
            )}

            {/* Customer Info */}
            {orderDetails && (
              <div className="bg-gray-800/50 backdrop-blur-sm rounded-xl p-6 border border-gray-700">
                <h3 className="font-semibold text-white flex items-center gap-2 mb-4">
                  <EnvelopeIcon className="h-5 w-5" />
                  Customer Information
                </h3>
                <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                  <div>
                    <p className="text-xs text-gray-500 mb-1">Customer Name</p>
                    <p className="text-white text-sm">{orderDetails?.customerName || user?.name || 'Guest'}</p>
                  </div>
                  <div>
                    <p className="text-xs text-gray-500 mb-1">Email Address</p>
                    <p className="text-white text-sm">{orderDetails?.customerEmail || user?.email || 'Not provided'}</p>
                  </div>
                  <div>
                    <p className="text-xs text-gray-500 mb-1">Phone Number</p>
                    <p className="text-white text-sm">{orderDetails?.customerPhone || 'Not provided'}</p>
                  </div>
                  <div>
                    <p className="text-xs text-gray-500 mb-1">Order Date</p>
                    <p className="text-white text-sm">
                      {orderDetails?.orderDate 
                        ? new Date(orderDetails.orderDate).toLocaleString()
                        : new Date().toLocaleString()}
                    </p>
                  </div>
                </div>
              </div>
            )}
          </div>

          {/* Sidebar - Actions */}
          <div className="space-y-6">
            {/* Action Buttons */}
            <div className="bg-gray-800/50 backdrop-blur-sm rounded-xl p-6 border border-gray-700 sticky top-24">
              <h3 className="font-semibold text-white mb-4">What would you like to do next?</h3>
              <div className="space-y-3">
                <Link
                  to="/orders"
                  className="w-full bg-gradient-to-r from-indigo-600 to-purple-600 hover:from-indigo-700 hover:to-purple-700 text-white font-semibold py-3 px-4 rounded-lg transition-all duration-200 flex items-center justify-center gap-2 group"
                >
                  <ShoppingBagIcon className="h-5 w-5 group-hover:scale-110 transition-transform" />
                  View My Orders
                </Link>
                
                <Link
                  to="/products"
                  className="w-full bg-gray-700 hover:bg-gray-600 text-white font-semibold py-3 px-4 rounded-lg transition-all duration-200 flex items-center justify-center gap-2 group"
                >
                  <ArrowRightIcon className="h-5 w-5 group-hover:translate-x-1 transition-transform" />
                  Continue Shopping
                </Link>
                
                <button
                  onClick={handlePrintOrder}
                  className="w-full bg-gray-700 hover:bg-gray-600 text-white font-semibold py-3 px-4 rounded-lg transition-all duration-200 flex items-center justify-center gap-2"
                >
                  <PrinterIcon className="h-5 w-5" />
                  Print Receipt
                </button>
                
                <button
                  onClick={handleShareOrder}
                  className="w-full bg-gray-700 hover:bg-gray-600 text-white font-semibold py-3 px-4 rounded-lg transition-all duration-200 flex items-center justify-center gap-2"
                >
                  <ShareIcon className="h-5 w-5" />
                  Share Order
                </button>
              </div>
            </div>

            {/* Customer Support */}
            <div className="bg-gradient-to-r from-indigo-600/10 to-purple-600/10 backdrop-blur-sm rounded-xl p-6 border border-indigo-500/30">
              <h3 className="font-semibold text-white mb-3 flex items-center gap-2">
                <PhoneIcon className="h-5 w-5 text-indigo-400" />
                Need Help?
              </h3>
              <p className="text-gray-300 text-sm mb-4">
                Our customer support team is available 24/7 to assist you with any questions about your order.
              </p>
              <div className="space-y-2 text-sm">
                <div className="flex items-center gap-2">
                  <EnvelopeIcon className="h-4 w-4 text-indigo-400" />
                  <a href="mailto:support@debugoman.com" className="text-gray-300 hover:text-white transition-colors">
                    support@debugoman.com
                  </a>
                </div>
                <div className="flex items-center gap-2">
                  <PhoneIcon className="h-4 w-4 text-indigo-400" />
                  <a href="tel:+96812345678" className="text-gray-300 hover:text-white transition-colors">
                    +968 1234 5678
                  </a>
                </div>
              </div>
            </div>
          </div>
        </div>

        {/* Trust Badges */}
        <div className="mt-8 pt-6 text-center border-t border-gray-700">
          <div className="flex flex-wrap justify-center gap-6 text-sm text-gray-500">
            <span className="flex items-center gap-2">✓ Secure Transaction</span>
            <span className="hidden sm:inline">•</span>
            <span className="flex items-center gap-2">✓ 30-Day Money Back Guarantee</span>
            <span className="hidden sm:inline">•</span>
            <span className="flex items-center gap-2">✓ 24/7 Customer Support</span>
            <span className="hidden sm:inline">•</span>
            <span className="flex items-center gap-2">✓ Free Returns</span>
          </div>
        </div>
      </div>
    );
  }

  // حالة الفشل
  if (paymentStatus === "failed") {
    return (
      <div className="max-w-2xl mx-auto px-4 py-20 text-center">
        <div className="inline-flex items-center justify-center w-20 h-20 bg-yellow-500/20 rounded-full mb-4">
          <ExclamationTriangleIcon className="h-12 w-12 text-yellow-500" />
        </div>
        <h1 className="text-3xl font-bold mb-4 text-white">Payment Status Unknown</h1>
        <p className="text-gray-400 mb-4">We couldn't verify your payment status.</p>
        {errorMessage && (
          <p className="text-yellow-400 text-sm mb-6 bg-yellow-500/10 border border-yellow-500/30 rounded-lg p-3">
            {errorMessage}
          </p>
        )}
        
        <div className="bg-gray-800/50 rounded-lg p-4 mb-6 text-left">
          <p className="text-sm text-gray-300 mb-2">📌 What you can do:</p>
          <ul className="text-sm text-gray-400 space-y-1 list-disc list-inside">
            <li>Check your email for order confirmation</li>
            <li>Check your bank statement to see if you were charged</li>
            <li>Contact our support team for assistance</li>
          </ul>
        </div>
        
        <div className="space-x-4">
          <Link
            to="/orders"
            className="bg-indigo-600 hover:bg-indigo-700 text-white font-semibold py-3 px-6 rounded-lg inline-block transition-colors"
          >
            View My Orders
          </Link>
          <Link
            to="/contact"
            className="bg-gray-700 hover:bg-gray-600 text-white font-semibold py-3 px-6 rounded-lg inline-block transition-colors"
          >
            Contact Support
          </Link>
        </div>
      </div>
    );
  }

  // حالة الانتظار
  return (
    <div className="max-w-2xl mx-auto px-4 py-20 text-center">
      <div className="inline-flex items-center justify-center w-20 h-20 bg-yellow-500/20 rounded-full mb-4">
        <ClockIcon className="h-12 w-12 text-yellow-500" />
      </div>
      <h1 className="text-3xl font-bold mb-4 text-white">Payment Pending</h1>
      <p className="text-gray-400 mb-4">
        Your payment is being processed. You will receive a confirmation email shortly.
      </p>
      <div className="animate-pulse mt-4">
        <p className="text-sm text-indigo-400">Waiting for confirmation...</p>
      </div>
      <div className="mt-6 flex justify-center gap-4">
        <Link to="/orders" className="text-indigo-400 hover:text-indigo-300 text-sm">
          Check order status →
        </Link>
        <Link to="/products" className="text-gray-400 hover:text-gray-300 text-sm">
          Continue Shopping →
        </Link>
      </div>
    </div>
  );
};

export default PaymentSuccess;