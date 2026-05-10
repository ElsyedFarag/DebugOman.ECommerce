import React, { useState, useEffect } from "react";
import { Link } from "react-router-dom";
import { motion, AnimatePresence } from "framer-motion";
import { 
  ShoppingBagIcon, 
  ClockIcon, 
  CheckCircleIcon, 
  XCircleIcon,
  TruckIcon,
  ArrowPathIcon,
  EyeIcon,
  MapPinIcon,
  CalendarIcon,
  CurrencyDollarIcon,
  ArchiveBoxIcon,
  RocketLaunchIcon
} from "@heroicons/react/24/outline";
import LoadingSpinner from "../components/common/LoadingSpinner";
import orderApi from "../api/orderApi";
import { useAuth } from "../contexts/AuthContext";
import { formatPrice } from "../utils/validators";
import toast from "react-hot-toast";

// Map OrderStatus enum values to display text and config
const ORDER_STATUS = {
  0: { text: "Draft", color: "bg-gray-500/20 text-gray-400 border-gray-500/30", icon: ArchiveBoxIcon, description: "Order is being prepared" },
  1: { text: "Pending", color: "bg-yellow-500/20 text-yellow-400 border-yellow-500/30", icon: ClockIcon, description: "Waiting for payment confirmation" },
  2: { text: "Confirmed", color: "bg-blue-500/20 text-blue-400 border-blue-500/30", icon: CheckCircleIcon, description: "Order has been confirmed" },
  3: { text: "Processing", color: "bg-purple-500/20 text-purple-400 border-purple-500/30", icon: ArrowPathIcon, description: "Your order is being prepared" },
  4: { text: "Ready to Ship", color: "bg-indigo-500/20 text-indigo-400 border-indigo-500/30", icon: RocketLaunchIcon, description: "Order is ready to be shipped" },
  5: { text: "Shipped", color: "bg-orange-500/20 text-orange-400 border-orange-500/30", icon: TruckIcon, description: "Your order is on the way" },
  6: { text: "Delivered", color: "bg-green-500/20 text-green-400 border-green-500/30", icon: CheckCircleIcon, description: "Your order has been delivered" },
  7: { text: "Completed", color: "bg-emerald-500/20 text-emerald-400 border-emerald-500/30", icon: CheckCircleIcon, description: "Order completed successfully" },
  8: { text: "Cancelled", color: "bg-red-500/20 text-red-400 border-red-500/30", icon: XCircleIcon, description: "Order has been cancelled" }
};

// Map PaymentStatus enum values
const PAYMENT_STATUS = {
  "Pending": { color: "text-yellow-400", bg: "bg-yellow-500/10", text: "Pending" },
  "Paid": { color: "text-green-400", bg: "bg-green-500/10", text: "Paid" },
  "Failed": { color: "text-red-400", bg: "bg-red-500/10", text: "Failed" },
  "Refunded": { color: "text-orange-400", bg: "bg-orange-500/10", text: "Refunded" }
};

const OrdersPage = () => {
  const { isAuthenticated } = useAuth();
  const [orders, setOrders] = useState([]);
  const [loading, setLoading] = useState(true);
  const [selectedOrder, setSelectedOrder] = useState(null);
  const [pagination, setPagination] = useState({
    page: 1,
    pageSize: 10,
    totalCount: 0,
    totalPages: 1
  });

  useEffect(() => {
    if (!isAuthenticated) {
      setLoading(false);
      return;
    }
    
    loadOrders();
  }, [isAuthenticated, pagination.page]);

  const loadOrders = async () => {
    try {
      setLoading(true);
      console.log("Loading orders...");
      const response = await orderApi.getMyOrders(pagination.page, pagination.pageSize);
      console.log("Orders response:", response);
      
      if (response.success && response.data) {
        setOrders(response.data);
        if (response.pagination) {
          setPagination(response.pagination);
        }
      } else {
        setOrders([]);
        if (response.error) {
          console.warn("Error loading orders:", response.error);
        }
      }
    } catch (error) {
      console.error("Error loading orders:", error);
      toast.error("Failed to load orders");
      setOrders([]);
    } finally {
      setLoading(false);
    }
  };

  const getOrderStatusConfig = (statusValue) => {
    // Handle both number and string status values
    let statusNum;
    if (typeof statusValue === 'string') {
      // Convert string status to number (e.g., "Pending" -> 1)
      const statusMap = {
        "Draft": 0, "Pending": 1, "Confirmed": 2, "Processing": 3,
        "ReadyToShip": 4, "Shipped": 5, "Delivered": 6, "Completed": 7, "Cancelled": 8
      };
      statusNum = statusMap[statusValue] ?? 1;
    } else {
      statusNum = statusValue;
    }
    return ORDER_STATUS[statusNum] || ORDER_STATUS[1]; // Default to Pending
  };

  const getPaymentStatusConfig = (paymentStatus) => {
    return PAYMENT_STATUS[paymentStatus] || PAYMENT_STATUS["Pending"];
  };

  const formatDate = (dateString) => {
    if (!dateString) return "Date not available";
    const date = new Date(dateString);
    return date.toLocaleDateString('en-US', {
      year: 'numeric',
      month: 'long',
      day: 'numeric',
      hour: '2-digit',
      minute: '2-digit'
    });
  };

  if (!isAuthenticated) {
    return (
      <div className="max-w-7xl mx-auto px-4 py-16 text-center">
        <ShoppingBagIcon className="h-24 w-24 mx-auto text-gray-600 mb-4" />
        <h2 className="text-2xl font-bold mb-4 text-white">Login Required</h2>
        <p className="text-gray-400 mb-8">Please login to view your orders</p>
        <Link to="/login" className="bg-gradient-to-r from-indigo-600 to-purple-600 hover:from-indigo-700 hover:to-purple-700 text-white font-semibold py-3 px-6 rounded-lg inline-block transition-all">
          Login to Account
        </Link>
      </div>
    );
  }

  if (loading) {
    return (
      <div className="flex items-center justify-center min-h-[60vh]">
        <LoadingSpinner size="lg" />
      </div>
    );
  }

  if (orders.length === 0) {
    return (
      <div className="max-w-7xl mx-auto px-4 py-16 text-center">
        <ShoppingBagIcon className="h-24 w-24 mx-auto text-gray-600 mb-4" />
        <h2 className="text-2xl font-bold mb-4 text-white">No Orders Yet</h2>
        <p className="text-gray-400 mb-8">You haven't placed any orders yet. Start shopping to see your orders here!</p>
        <Link to="/products" className="bg-gradient-to-r from-indigo-600 to-purple-600 hover:from-indigo-700 hover:to-purple-700 text-white font-semibold py-3 px-6 rounded-lg inline-block transition-all">
          Start Shopping
        </Link>
      </div>
    );
  }

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 pb-24 md:pb-8">
      {/* Header */}
      <div className="mb-8">
        <h1 className="text-3xl font-bold gradient-text mb-2">My Orders</h1>
        <p className="text-gray-400">Track and manage all your orders in one place</p>
      </div>
      
      {/* Orders List */}
      <div className="space-y-6">
        <AnimatePresence>
          {orders.map((order, index) => {
            const statusConfig = getOrderStatusConfig(order.status);
            const StatusIcon = statusConfig.icon;
            const paymentConfig = getPaymentStatusConfig(order.paymentStatus);
            
            return (
              <motion.div
                key={order.id}
                initial={{ opacity: 0, y: 20 }}
                animate={{ opacity: 1, y: 0 }}
                exit={{ opacity: 0, y: -20 }}
                transition={{ delay: index * 0.05 }}
                className="bg-gray-800/50 backdrop-blur-sm rounded-xl border border-gray-700 overflow-hidden hover:border-indigo-500/30 transition-all duration-300"
              >
                {/* Order Header */}
                <div className="p-6 border-b border-gray-700 bg-gray-800/30">
                  <div className="flex flex-wrap justify-between items-center gap-4">
                    <div className="space-y-1">
                      <div className="flex items-center gap-2">
                        <span className="text-sm text-gray-400">Order #</span>
                        <span className="text-white font-mono font-semibold">{order.orderNumber}</span>
                      </div>
                      <div className="flex items-center gap-2 text-sm text-gray-500">
                        <CalendarIcon className="h-4 w-4" />
                        <span>{formatDate(order.createdAt)}</span>
                      </div>
                    </div>
                    
                    <div className="flex items-center gap-3">
                      {/* Payment Status Badge */}
                      <div className={`px-3 py-1 rounded-full text-xs font-medium ${paymentConfig.bg} ${paymentConfig.color}`}>
                        {paymentConfig.text}
                      </div>
                      
                      {/* Order Status Badge */}
                      <div className={`flex items-center gap-2 px-3 py-1 rounded-full text-sm font-medium border ${statusConfig.color}`}>
                        <StatusIcon className="h-4 w-4" />
                        <span>{statusConfig.text}</span>
                      </div>
                    </div>
                    
                    <div className="text-right">
                      <div className="flex items-center gap-1 text-lg font-bold text-indigo-400">
                        <CurrencyDollarIcon className="h-5 w-5" />
                        {formatPrice(order.totalAmount)}
                      </div>
                      <p className="text-xs text-gray-500">{order.itemsCount || 0} items</p>
                    </div>
                  </div>
                </div>
                
                {/* Order Content */}
                <div className="p-6">
                  {/* Status Description */}
                  <p className="text-sm text-gray-400 mb-4">{statusConfig.description}</p>
                  
                  {/* Action Buttons */}
                  <div className="flex items-center justify-between">
                    <button
                      onClick={() => setSelectedOrder(selectedOrder?.id === order.id ? null : order)}
                      className="text-indigo-400 hover:text-indigo-300 text-sm flex items-center gap-2 transition-colors"
                    >
                      <EyeIcon className="h-4 w-4" />
                      {selectedOrder?.id === order.id ? "Hide Details" : "View Order Details"}
                    </button>
                    
                    <Link
                      to={`/track-order/${order.id}`}
                      className="text-gray-400 hover:text-white text-sm transition-colors"
                    >
                      Track Order →
                    </Link>
                  </div>
                  
                  {/* Expanded Details */}
                  <AnimatePresence>
                    {selectedOrder?.id === order.id && (
                      <motion.div
                        initial={{ opacity: 0, height: 0 }}
                        animate={{ opacity: 1, height: "auto" }}
                        exit={{ opacity: 0, height: 0 }}
                        transition={{ duration: 0.3 }}
                        className="mt-6 pt-6 border-t border-gray-700"
                      >
                        <OrderDetailsLoader orderId={order.id} />
                      </motion.div>
                    )}
                  </AnimatePresence>
                </div>
              </motion.div>
            );
          })}
        </AnimatePresence>
      </div>
      
      {/* Pagination */}
      {pagination.totalPages > 1 && (
        <div className="flex justify-center gap-2 mt-8">
          <button
            onClick={() => setPagination(prev => ({ ...prev, page: prev.page - 1 }))}
            disabled={pagination.page === 1}
            className="px-4 py-2 bg-gray-700 rounded-lg disabled:opacity-50 disabled:cursor-not-allowed hover:bg-gray-600 transition-colors"
          >
            Previous
          </button>
          <span className="px-4 py-2 text-gray-400">
            Page {pagination.page} of {pagination.totalPages}
          </span>
          <button
            onClick={() => setPagination(prev => ({ ...prev, page: prev.page + 1 }))}
            disabled={pagination.page === pagination.totalPages}
            className="px-4 py-2 bg-gray-700 rounded-lg disabled:opacity-50 disabled:cursor-not-allowed hover:bg-gray-600 transition-colors"
          >
            Next
          </button>
        </div>
      )}
    </div>
  );
};

// Component to load full order details
const OrderDetailsLoader = ({ orderId }) => {
  const [orderDetails, setOrderDetails] = useState(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const loadOrderDetails = async () => {
      try {
        const response = await orderApi.getOrderById(orderId);
        if (response.success && response.data) {
          setOrderDetails(response.data);
        }
      } catch (error) {
        console.error("Error loading order details:", error);
      } finally {
        setLoading(false);
      }
    };
    loadOrderDetails();
  }, [orderId]);

  if (loading) {
    return (
      <div className="flex justify-center py-8">
        <LoadingSpinner size="sm" />
      </div>
    );
  }

  if (!orderDetails) {
    return (
      <div className="text-center py-8 text-gray-400">
        Failed to load order details
      </div>
    );
  }

  return (
    <div className="space-y-6">
      {/* Order Items */}
      <div>
        <h4 className="font-semibold text-white mb-3 flex items-center gap-2">
          <ShoppingBagIcon className="h-5 w-5 text-indigo-400" />
          Order Items
        </h4>
        <div className="space-y-3">
          {orderDetails.items?.map((item, idx) => (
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
      </div>

      {/* Order Summary */}
      <div className="bg-gray-700/30 rounded-lg p-4">
        <h4 className="font-semibold text-white mb-3">Order Summary</h4>
        <div className="space-y-2">
          <div className="flex justify-between text-sm">
            <span className="text-gray-400">Subtotal</span>
            <span className="text-white">{formatPrice(orderDetails.subtotal)}</span>
          </div>
          <div className="flex justify-between text-sm">
            <span className="text-gray-400">Shipping Cost</span>
            <span className="text-white">{orderDetails.shippingCost === 0 ? 'FREE' : formatPrice(orderDetails.shippingCost)}</span>
          </div>
          <div className="flex justify-between text-sm">
            <span className="text-gray-400">Tax</span>
            <span className="text-white">{formatPrice(orderDetails.tax || 0)}</span>
          </div>
          <div className="flex justify-between text-sm">
            <span className="text-gray-400">Discount</span>
            <span className="text-red-400">-{formatPrice(orderDetails.discount || 0)}</span>
          </div>
          <div className="flex justify-between text-lg font-bold pt-2 border-t border-gray-600">
            <span className="text-white">Total</span>
            <span className="text-indigo-400">{formatPrice(orderDetails.totalAmount)}</span>
          </div>
        </div>
      </div>

      {/* Shipping Information */}
      {orderDetails.shippingAddress && (
        <div className="bg-gray-700/30 rounded-lg p-4">
          <h4 className="font-semibold text-white mb-3 flex items-center gap-2">
            <MapPinIcon className="h-5 w-5 text-indigo-400" />
            Shipping Information
          </h4>
          <div className="space-y-2 text-sm">
            <p className="text-gray-300">
              {orderDetails.shippingAddress}
              {orderDetails.shippingCity && `, ${orderDetails.shippingCity}`}
              {orderDetails.shippingState && `, ${orderDetails.shippingState}`}
              {orderDetails.shippingZipCode && ` ${orderDetails.shippingZipCode}`}
            </p>
            <div className="flex justify-between">
              <span className="text-gray-400">Shipping Method:</span>
              <span className="text-white capitalize">{orderDetails.shippingMethod || 'Standard'}</span>
            </div>
          </div>
        </div>
      )}

      {/* Customer Information */}
      <div className="bg-gray-700/30 rounded-lg p-4">
        <h4 className="font-semibold text-white mb-3">Customer Information</h4>
        <div className="grid grid-cols-1 md:grid-cols-2 gap-3 text-sm">
          <div>
            <p className="text-gray-400">Name</p>
            <p className="text-white">{orderDetails.customerName || 'N/A'}</p>
          </div>
          <div>
            <p className="text-gray-400">Email</p>
            <p className="text-white">{orderDetails.customerEmail || 'N/A'}</p>
          </div>
          <div>
            <p className="text-gray-400">Phone</p>
            <p className="text-white">{orderDetails.customerPhone || 'N/A'}</p>
          </div>
          <div>
            <p className="text-gray-400">Order Date</p>
            <p className="text-white">{new Date(orderDetails.orderDate).toLocaleDateString()}</p>
          </div>
        </div>
      </div>
    </div>
  );
};

export default OrdersPage;