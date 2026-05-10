import React, { useState, useEffect } from "react";
import { useParams, Link, useNavigate } from "react-router-dom";
import { motion } from "framer-motion";
import { 
  TruckIcon, 
  ClockIcon, 
  CheckCircleIcon, 
  XCircleIcon,
  MapPinIcon,
  CalendarIcon,
  PhoneIcon,
  EnvelopeIcon,
  ArrowLeftIcon,
  ArrowPathIcon,
  ShoppingBagIcon,
  DocumentTextIcon,
  UserIcon,
  CurrencyDollarIcon,
  ArchiveBoxIcon,
  RocketLaunchIcon
} from "@heroicons/react/24/outline";
import LoadingSpinner from "../components/common/LoadingSpinner";
import orderApi from "../api/orderApi";
import { useAuth } from "../contexts/AuthContext";
import { formatPrice } from "../utils/validators";
import toast from "react-hot-toast";

// Order status mapping (matching the enum)
const ORDER_STATUS_INFO = {
  "Draft": { order: 0, text: "Draft", color: "text-gray-400", step: 0 },
  "Pending": { order: 1, text: "Pending", color: "text-yellow-400", step: 1 },
  "Confirmed": { order: 2, text: "Confirmed", color: "text-blue-400", step: 2 },
  "Processing": { order: 3, text: "Processing", color: "text-purple-400", step: 3 },
  "ReadyToShip": { order: 4, text: "Ready to Ship", color: "text-indigo-400", step: 4 },
  "Shipped": { order: 5, text: "Shipped", color: "text-orange-400", step: 5 },
  "Delivered": { order: 6, text: "Delivered", color: "text-green-400", step: 6 },
  "Completed": { order: 7, text: "Completed", color: "text-emerald-400", step: 7 },
  "Cancelled": { order: 8, text: "Cancelled", color: "text-red-400", step: 8 }
};

const TrackOrderPage = () => {
  const { orderId } = useParams();
  const navigate = useNavigate();
  const { isAuthenticated } = useAuth();
  const [order, setOrder] = useState(null);
  const [loading, setLoading] = useState(true);
  const [trackingHistory, setTrackingHistory] = useState([]);
  const [estimatedDelivery, setEstimatedDelivery] = useState(null);

  useEffect(() => {
    if (!isAuthenticated) {
      navigate("/login", { state: { from: `/track-order/${orderId}` } });
      return;
    }
    
    if (orderId) {
      loadOrderDetails();
    }
  }, [orderId, isAuthenticated]);

  const loadOrderDetails = async () => {
    try {
      setLoading(true);
      const response = await orderApi.getOrderById(orderId);
      console.log("Order details:", response);
      
      if (response.success && response.data) {
        setOrder(response.data);
        generateTrackingHistory(response.data);
        calculateEstimatedDelivery(response.data);
      } else {
        toast.error(response.error || "Failed to load order details");
        navigate("/orders");
      }
    } catch (error) {
      console.error("Error loading order:", error);
      toast.error("Failed to load order details");
      navigate("/orders");
    } finally {
      setLoading(false);
    }
  };

  const getOrderStep = (status) => {
    const statusInfo = ORDER_STATUS_INFO[status];
    return statusInfo ? statusInfo.step : 0;
  };

  const generateTrackingHistory = (orderData) => {
    const history = [];
    const orderDate = new Date(orderData.orderDate || orderData.createdAt);
    const currentStep = getOrderStep(orderData.status);
    
    // Define all possible steps
    const steps = [
      { key: "Draft", status: "Order Created", icon: ArchiveBoxIcon, step: 0 },
      { key: "Pending", status: "Payment Pending", icon: ClockIcon, step: 1 },
      { key: "Confirmed", status: "Payment Confirmed", icon: CheckCircleIcon, step: 2 },
      { key: "Processing", status: "Processing", icon: ArrowPathIcon, step: 3 },
      { key: "ReadyToShip", status: "Ready to Ship", icon: RocketLaunchIcon, step: 4 },
      { key: "Shipped", status: "Shipped", icon: TruckIcon, step: 5 },
      { key: "Delivered", status: "Delivered", icon: CheckCircleIcon, step: 6 },
      { key: "Completed", status: "Completed", icon: CheckCircleIcon, step: 7 }
    ];
    
    // Add timestamps for each step (simulated based on order date)
    steps.forEach((step, index) => {
      const stepDate = new Date(orderDate);
      if (index === 0) {
        // Order placed date
        stepDate.setHours(orderDate.getHours());
      } else if (index === 1) {
        // Payment confirmed - same day, few hours later
        stepDate.setHours(orderDate.getHours() + 2);
      } else if (index === 2) {
        // Confirmed - next day
        stepDate.setDate(orderDate.getDate() + 1);
      } else if (index === 3) {
        // Processing - 2 days later
        stepDate.setDate(orderDate.getDate() + 2);
      } else if (index === 4) {
        // Ready to ship - 3 days later
        stepDate.setDate(orderDate.getDate() + 3);
      } else if (index === 5) {
        // Shipped - 4 days later
        stepDate.setDate(orderDate.getDate() + 4);
      } else if (index === 6) {
        // Delivered - 7 days later
        stepDate.setDate(orderDate.getDate() + 7);
      } else if (index === 7) {
        // Completed - 10 days later
        stepDate.setDate(orderDate.getDate() + 10);
      }
      
      history.push({
        status: step.status,
        date: stepDate,
        description: getStepDescription(step.key, orderData),
        completed: currentStep >= step.step,
        isCurrent: currentStep === step.step,
        icon: step.icon
      });
    });
    
    setTrackingHistory(history);
  };

  const getStepDescription = (stepKey, orderData) => {
    const descriptions = {
      "Draft": "Your order has been created and is being prepared",
      "Pending": "Waiting for payment confirmation",
      "Confirmed": `Payment of ${formatPrice(orderData.totalAmount)} has been confirmed`,
      "Processing": "Your order is being prepared for shipping",
      "ReadyToShip": "Your order is packed and ready to be shipped",
      "Shipped": "Your order has been shipped and is on its way",
      "Delivered": "Your order has been delivered successfully",
      "Completed": "Order completed successfully. Thank you for shopping with us!"
    };
    return descriptions[stepKey] || "Processing your order";
  };

  const calculateEstimatedDelivery = (orderData) => {
    const orderDate = new Date(orderData.orderDate || orderData.createdAt);
    const estimated = new Date(orderDate);
    
    // Base on order status
    if (orderData.status === "Delivered" || orderData.status === "Completed") {
      // Already delivered
      setEstimatedDelivery(null);
      return;
    }
    
    // Estimate based on shipping method
    switch (orderData.shippingMethod?.toLowerCase()) {
      case "overnight":
        estimated.setDate(orderDate.getDate() + 1);
        break;
      case "express":
        estimated.setDate(orderDate.getDate() + 3);
        break;
      default:
        estimated.setDate(orderDate.getDate() + 7);
    }
    
    setEstimatedDelivery(estimated);
  };

  const getStatusColor = (status) => {
    const info = ORDER_STATUS_INFO[status];
    if (!info) return "text-gray-400 bg-gray-500/10 border-gray-500/30";
    return `${info.color} bg-${info.color.split('-')[1]}-500/10 border-${info.color.split('-')[1]}-500/30`;
  };

  const getProgressPercentage = () => {
    if (!order) return 0;
    const currentStep = getOrderStep(order.status);
    const totalSteps = 7; // From Draft to Completed
    if (order.status === "Completed") return 100;
    if (order.status === "Cancelled") return 0;
    return (currentStep / totalSteps) * 100;
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center min-h-[60vh]">
        <LoadingSpinner size="lg" />
      </div>
    );
  }

  if (!order) {
    return null;
  }

  const statusColor = getStatusColor(order.status);
  const progressPercentage = getProgressPercentage();
  const isCancelled = order.status === "Cancelled";

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 pb-24 md:pb-8">
      {/* Header with Back Button */}
      <div className="flex items-center justify-between mb-8">
        <div className="flex items-center gap-4">
          <Link
            to="/orders"
            className="p-2 bg-gray-800/50 rounded-lg hover:bg-gray-700 transition-colors"
          >
            <ArrowLeftIcon className="h-5 w-5 text-gray-400" />
          </Link>
          <div>
            <h1 className="text-3xl font-bold gradient-text">Track Your Order</h1>
            <p className="text-gray-400 mt-1">Order #{order.orderNumber}</p>
          </div>
        </div>
        
        <button
          onClick={loadOrderDetails}
          className="flex items-center gap-2 px-4 py-2 bg-gray-800/50 rounded-lg hover:bg-gray-700 transition-colors"
        >
          <ArrowPathIcon className="h-4 w-4 text-gray-400" />
          <span className="text-sm text-gray-300">Refresh</span>
        </button>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Main Content - Tracking Timeline */}
        <div className="lg:col-span-2 space-y-6">
          {/* Order Status Card */}
          <motion.div
            initial={{ opacity: 0, y: 20 }}
            animate={{ opacity: 1, y: 0 }}
            className="bg-gray-800/50 backdrop-blur-sm rounded-xl border border-gray-700 p-6"
          >
            <div className="flex items-center justify-between mb-6">
              <div className="flex items-center gap-3">
                <ShoppingBagIcon className="h-8 w-8 text-indigo-400" />
                <div>
                  <h2 className="text-xl font-semibold text-white">Order Status</h2>
                  <p className="text-sm text-gray-400">Current status of your order</p>
                </div>
              </div>
              <div className={`px-4 py-2 rounded-full text-sm font-semibold border ${statusColor}`}>
                {ORDER_STATUS_INFO[order.status]?.text || order.status}
              </div>
            </div>
            
            {/* Progress Bar - only show if not cancelled */}
            {!isCancelled && (
              <div className="mb-6">
                <div className="flex justify-between text-sm text-gray-400 mb-2">
                  <span>Order Placed</span>
                  <span>Confirmed</span>
                  <span>Processing</span>
                  <span>Shipped</span>
                  <span>Delivered</span>
                </div>
                <div className="relative h-2 bg-gray-700 rounded-full overflow-hidden">
                  <div 
                    className="absolute left-0 top-0 h-full bg-gradient-to-r from-indigo-600 to-purple-600 rounded-full transition-all duration-500"
                    style={{ width: `${progressPercentage}%` }}
                  />
                </div>
              </div>
            )}
            
            {/* Estimated Delivery - only show if not delivered/cancelled */}
            {estimatedDelivery && !isCancelled && order.status !== "Delivered" && order.status !== "Completed" && (
              <div className="bg-indigo-600/10 border border-indigo-500/30 rounded-lg p-4">
                <div className="flex items-center gap-3">
                  <TruckIcon className="h-6 w-6 text-indigo-400" />
                  <div>
                    <p className="text-sm text-gray-400">Estimated Delivery Date</p>
                    <p className="text-lg font-semibold text-white">
                      {estimatedDelivery?.toLocaleDateString('en-US', {
                        weekday: 'long',
                        year: 'numeric',
                        month: 'long',
                        day: 'numeric'
                      })}
                    </p>
                  </div>
                </div>
              </div>
            )}

            {/* Cancelled Message */}
            {isCancelled && (
              <div className="bg-red-600/10 border border-red-500/30 rounded-lg p-4">
                <div className="flex items-center gap-3">
                  <XCircleIcon className="h-6 w-6 text-red-400" />
                  <div>
                    <p className="text-sm text-red-400">Order Cancelled</p>
                    <p className="text-sm text-gray-300 mt-1">
                      This order has been cancelled. If you have any questions, please contact support.
                    </p>
                  </div>
                </div>
              </div>
            )}
          </motion.div>

          {/* Tracking Timeline - only show if not cancelled */}
          {!isCancelled && (
            <motion.div
              initial={{ opacity: 0, y: 20 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ delay: 0.1 }}
              className="bg-gray-800/50 backdrop-blur-sm rounded-xl border border-gray-700 p-6"
            >
              <h2 className="text-xl font-semibold text-white mb-6 flex items-center gap-2">
                <DocumentTextIcon className="h-6 w-6 text-indigo-400" />
                Tracking History
              </h2>
              
              <div className="relative">
                {/* Vertical Line */}
                <div className="absolute left-6 top-0 bottom-0 w-0.5 bg-gray-700"></div>
                
                {/* Timeline Items */}
                <div className="space-y-6">
                  {trackingHistory.map((item, index) => {
                    const Icon = item.icon;
                    const isCompleted = item.completed;
                    const isCurrent = item.isCurrent;
                    
                    return (
                      <div key={index} className="relative flex gap-4">
                        {/* Timeline Icon */}
                        <div className={`
                          relative z-10 flex-shrink-0 w-12 h-12 rounded-full flex items-center justify-center
                          ${isCompleted ? 'bg-green-500/20 border-green-500/50' : 
                            isCurrent ? 'bg-indigo-500/20 border-indigo-500/50 animate-pulse' : 
                            'bg-gray-700/50 border-gray-600'}
                          border-2
                        `}>
                          <Icon className={`h-6 w-6 ${isCompleted ? 'text-green-500' : isCurrent ? 'text-indigo-500' : 'text-gray-500'}`} />
                        </div>
                        
                        {/* Timeline Content */}
                        <div className="flex-1 pb-6">
                          <div className="flex flex-wrap justify-between items-start gap-2">
                            <div>
                              <h3 className={`font-semibold ${isCompleted ? 'text-green-400' : isCurrent ? 'text-indigo-400' : 'text-gray-400'}`}>
                                {item.status}
                              </h3>
                              <p className="text-sm text-gray-500 mt-1">{item.description}</p>
                            </div>
                            <div className="text-right">
                              <p className="text-xs text-gray-500">
                                {item.date.toLocaleDateString('en-US', {
                                  month: 'short',
                                  day: 'numeric',
                                  year: 'numeric'
                                })}
                              </p>
                              {isCompleted && (
                                <span className="text-xs text-green-500 mt-1 block">✓ Completed</span>
                              )}
                              {isCurrent && (
                                <span className="text-xs text-indigo-500 mt-1 block">In Progress</span>
                              )}
                            </div>
                          </div>
                        </div>
                      </div>
                    );
                  })}
                </div>
              </div>
            </motion.div>
          )}
        </div>

        {/* Sidebar - Order Information */}
        <div className="space-y-6">
          {/* Order Summary */}
          <motion.div
            initial={{ opacity: 0, x: 20 }}
            animate={{ opacity: 1, x: 0 }}
            className="bg-gray-800/50 backdrop-blur-sm rounded-xl border border-gray-700 p-6"
          >
            <h3 className="font-semibold text-white mb-4">Order Summary</h3>
            <div className="space-y-3">
              <div className="flex justify-between text-sm">
                <span className="text-gray-400">Subtotal</span>
                <span className="text-white">{formatPrice(order.subtotal)}</span>
              </div>
              <div className="flex justify-between text-sm">
                <span className="text-gray-400">Shipping</span>
                <span className="text-white">{order.shippingCost === 0 ? 'FREE' : formatPrice(order.shippingCost)}</span>
              </div>
              <div className="flex justify-between text-sm">
                <span className="text-gray-400">Tax</span>
                <span className="text-white">{formatPrice(order.tax || 0)}</span>
              </div>
              <div className="flex justify-between text-sm">
                <span className="text-gray-400">Discount</span>
                <span className="text-red-400">-{formatPrice(order.discount || 0)}</span>
              </div>
              <div className="border-t border-gray-700 pt-3 mt-3">
                <div className="flex justify-between font-bold">
                  <span className="text-white">Total</span>
                  <span className="text-indigo-400 text-lg">{formatPrice(order.totalAmount)}</span>
                </div>
              </div>
            </div>
          </motion.div>

          {/* Shipping Information */}
          <motion.div
            initial={{ opacity: 0, x: 20 }}
            animate={{ opacity: 1, x: 0 }}
            transition={{ delay: 0.1 }}
            className="bg-gray-800/50 backdrop-blur-sm rounded-xl border border-gray-700 p-6"
          >
            <h3 className="font-semibold text-white mb-4 flex items-center gap-2">
              <MapPinIcon className="h-5 w-5 text-indigo-400" />
              Shipping Address
            </h3>
            <div className="space-y-2 text-sm">
              <p className="text-gray-300">{order.shippingAddress}</p>
              <p className="text-gray-300">
                {order.shippingCity && `${order.shippingCity}, `}
                {order.shippingState && `${order.shippingState} `}
                {order.shippingZipCode && order.shippingZipCode}
              </p>
              <div className="mt-3 pt-3 border-t border-gray-700">
                <p className="text-gray-400">Shipping Method</p>
                <p className="text-white capitalize font-medium">{order.shippingMethod || 'Standard Shipping'}</p>
              </div>
            </div>
          </motion.div>

          {/* Customer Information */}
          <motion.div
            initial={{ opacity: 0, x: 20 }}
            animate={{ opacity: 1, x: 0 }}
            transition={{ delay: 0.2 }}
            className="bg-gray-800/50 backdrop-blur-sm rounded-xl border border-gray-700 p-6"
          >
            <h3 className="font-semibold text-white mb-4">Customer Details</h3>
            <div className="space-y-3">
              <div className="flex items-center gap-3 text-sm">
                <div className="w-8 h-8 bg-indigo-500/20 rounded-full flex items-center justify-center">
                  <UserIcon className="h-4 w-4 text-indigo-400" />
                </div>
                <div>
                  <p className="text-gray-400 text-xs">Customer Name</p>
                  <p className="text-white font-medium">{order.customerName || 'N/A'}</p>
                </div>
              </div>
              <div className="flex items-center gap-3 text-sm">
                <div className="w-8 h-8 bg-indigo-500/20 rounded-full flex items-center justify-center">
                  <EnvelopeIcon className="h-4 w-4 text-indigo-400" />
                </div>
                <div>
                  <p className="text-gray-400 text-xs">Email Address</p>
                  <p className="text-white font-medium">{order.customerEmail || 'N/A'}</p>
                </div>
              </div>
              <div className="flex items-center gap-3 text-sm">
                <div className="w-8 h-8 bg-indigo-500/20 rounded-full flex items-center justify-center">
                  <PhoneIcon className="h-4 w-4 text-indigo-400" />
                </div>
                <div>
                  <p className="text-gray-400 text-xs">Phone Number</p>
                  <p className="text-white font-medium">{order.customerPhone || 'N/A'}</p>
                </div>
              </div>
              <div className="flex items-center gap-3 text-sm">
                <div className="w-8 h-8 bg-indigo-500/20 rounded-full flex items-center justify-center">
                  <CalendarIcon className="h-4 w-4 text-indigo-400" />
                </div>
                <div>
                  <p className="text-gray-400 text-xs">Order Date</p>
                  <p className="text-white font-medium">
                    {new Date(order.orderDate || order.createdAt).toLocaleDateString('en-US', {
                      year: 'numeric',
                      month: 'long',
                      day: 'numeric'
                    })}
                  </p>
                </div>
              </div>
            </div>
          </motion.div>

          {/* Need Help Card */}
          <motion.div
            initial={{ opacity: 0, x: 20 }}
            animate={{ opacity: 1, x: 0 }}
            transition={{ delay: 0.3 }}
            className="bg-gradient-to-r from-indigo-600/10 to-purple-600/10 backdrop-blur-sm rounded-xl p-6 border border-indigo-500/30"
          >
            <h3 className="font-semibold text-white mb-3">Need Help?</h3>
            <p className="text-gray-300 text-sm mb-4">
              Have questions about your order? Our support team is here to help.
            </p>
            <div className="space-y-2">
              <Link
                to="/contact"
                className="block w-full text-center bg-indigo-600 hover:bg-indigo-700 text-white font-semibold py-2 px-4 rounded-lg transition-colors"
              >
                Contact Support
              </Link>
              <a
                href="tel:+96812345678"
                className="block w-full text-center bg-gray-700 hover:bg-gray-600 text-white font-semibold py-2 px-4 rounded-lg transition-colors"
              >
                Call Us: +968 1234 5678
              </a>
            </div>
          </motion.div>
        </div>
      </div>

      {/* Order Items Preview */}
      <motion.div
        initial={{ opacity: 0, y: 20 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ delay: 0.4 }}
        className="mt-6 bg-gray-800/50 backdrop-blur-sm rounded-xl border border-gray-700 p-6"
      >
        <h3 className="font-semibold text-white mb-4 flex items-center gap-2">
          <ShoppingBagIcon className="h-5 w-5 text-indigo-400" />
          Order Items ({order.items?.length || 0})
        </h3>
        <div className="space-y-3">
          {order.items?.map((item, idx) => (
            <div key={idx} className="flex items-center gap-4 py-3 border-b border-gray-700 last:border-0">
              <div className="w-16 h-16 bg-gray-700 rounded-lg flex items-center justify-center">
                {item.imageUrl ? (
                  <img src={item.imageUrl} alt={item.productName} className="w-full h-full object-cover rounded-lg" />
                ) : (
                  <ShoppingBagIcon className="h-8 w-8 text-gray-500" />
                )}
              </div>
              <div className="flex-1">
                <p className="font-medium text-white">{item.productName}</p>
                {item.variantName && (
                  <p className="text-xs text-indigo-400 mt-1">Variant: {item.variantName}</p>
                )}
                <div className="flex items-center gap-4 mt-1 text-sm text-gray-400">
                  <span>Quantity: {item.quantity}</span>
                  <span>Unit Price: {formatPrice(item.unitPrice)}</span>
                </div>
              </div>
              <p className="font-semibold text-indigo-400">{formatPrice(item.totalPrice)}</p>
            </div>
          ))}
        </div>
      </motion.div>
    </div>
  );
};

export default TrackOrderPage;