import React, { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { motion, AnimatePresence } from "framer-motion";
import { useCart } from "../contexts/CartContext";
import { useAuth } from "../contexts/AuthContext";
import AuthModal from "../components/forms/AuthModal";
import { TrashIcon, PlusIcon, MinusIcon, ShoppingBagIcon, ArrowLeftIcon, UserCircleIcon } from "@heroicons/react/24/outline";
import { formatPrice } from "../utils/validators";
import toast from "react-hot-toast";

const CartPage = () => {
  const navigate = useNavigate();
  const { cart, removeFromCart, updateQuantity, clearCart } = useCart();
  const { isAuthenticated } = useAuth();
  const [isAuthModalOpen, setIsAuthModalOpen] = useState(false);
  const [pendingCheckout, setPendingCheckout] = useState(false);

  const handleProceedToCheckout = () => {
    if (isAuthenticated) {
      navigate("/checkout");
    } else {
      setPendingCheckout(true);
      setIsAuthModalOpen(true);
      toast("Please login or create an account to continue to checkout", {
        duration: 4000,
        icon: "🔐",
        style: { background: "#1f2937", color: "#fbbf24", border: "1px solid #f59e0b" }
      });
    }
  };

  const handleAuthSuccess = () => {
    setIsAuthModalOpen(false);
    if (pendingCheckout) {
      setPendingCheckout(false);
      navigate("/checkout");
    }
  };

  const handleUpdateQuantity = (item, newQuantity) => {
    if (newQuantity < 1) return;
    if (newQuantity > item.stock) {
      toast.error(`Only ${item.stock} items available`);
      return;
    }
    updateQuantity(item.productId, item.variantId, newQuantity);
  };

  const handleRemoveItem = (item) => {
    removeFromCart(item.productId, item.variantId);
  };

  if (cart.items.length === 0) {
    return (
      <div className="max-w-7xl mx-auto px-4 py-16 text-center pb-32 md:pb-16">
        <ShoppingBagIcon className="h-24 w-24 mx-auto text-gray-600 mb-4" />
        <h2 className="text-2xl font-bold mb-4">Your cart is empty</h2>
        <p className="text-gray-400 mb-8">Looks like you haven't added any products yet.</p>
        <Link to="/products" className="btn-primary inline-block px-6 py-3">
          Start Shopping
        </Link>
      </div>
    );
  }

  return (
    <>
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 pb-24 md:pb-8">
        <h1 className="text-3xl font-bold mb-8 gradient-text">Shopping Cart</h1>
        
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-8">
          {/* Cart Items */}
          <div className="lg:col-span-2">
            <div className="bg-gray-800/50 backdrop-blur-sm rounded-xl overflow-hidden">
              <div className="hidden md:grid grid-cols-12 gap-4 p-4 bg-gray-700/30 text-sm font-semibold text-gray-300">
                <div className="col-span-6">Product</div>
                <div className="col-span-2 text-center">Price</div>
                <div className="col-span-2 text-center">Quantity</div>
                <div className="col-span-2 text-center">Total</div>
              </div>
              
              <AnimatePresence>
                {cart.items.map((item) => (
                  <motion.div
                    key={`${item.productId}_${item.variantId || 0}`}
                    initial={{ opacity: 0, height: 0 }}
                    animate={{ opacity: 1, height: "auto" }}
                    exit={{ opacity: 0, height: 0 }}
                    className="grid grid-cols-1 md:grid-cols-12 gap-4 p-4 border-t border-gray-700"
                  >
                    <div className="col-span-6 flex gap-4">
                      <img src={item.image} alt={item.name} className="w-20 h-20 object-cover rounded-lg" />
                      <div>
                        <h3 className="font-semibold">{item.name}</h3>
                        <p className="text-sm text-gray-400">{item.category}</p>
                        {item.variantName && (
                          <p className="text-xs text-indigo-400 mt-1">Variant: {item.variantName}</p>
                        )}
                        <button onClick={() => handleRemoveItem(item)} className="text-red-400 text-sm hover:text-red-300 mt-2 flex items-center gap-1 transition-colors">
                          <TrashIcon className="h-4 w-4" /> Remove
                        </button>
                      </div>
                    </div>
                    
                    <div className="col-span-2 flex items-center justify-start md:justify-center">
                      <span className="font-semibold">{formatPrice(item.price)}</span>
                    </div>
                    
                    <div className="col-span-2 flex items-center justify-start md:justify-center">
                      <div className="flex items-center space-x-3">
                        <button onClick={() => handleUpdateQuantity(item, item.quantity - 1)} className="bg-gray-700 hover:bg-gray-600 p-2 rounded-lg transition-colors">
                          <MinusIcon className="h-4 w-4" />
                        </button>
                        <span className="w-8 text-center font-semibold">{item.quantity}</span>
                        <button onClick={() => handleUpdateQuantity(item, item.quantity + 1)} className="bg-gray-700 hover:bg-gray-600 p-2 rounded-lg transition-colors">
                          <PlusIcon className="h-4 w-4" />
                        </button>
                      </div>
                    </div>
                    
                    <div className="col-span-2 flex items-center justify-start md:justify-center font-bold text-indigo-400">
                      {formatPrice(item.price * item.quantity)}
                    </div>
                  </motion.div>
                ))}
              </AnimatePresence>
            </div>
            
            <div className="mt-4 flex justify-between items-center">
              <button onClick={clearCart} className="text-red-400 hover:text-red-300 transition-colors flex items-center gap-2">
                <TrashIcon className="h-4 w-4" /> Clear Cart
              </button>
              <Link to="/products" className="text-indigo-400 hover:text-indigo-300 transition-colors flex items-center gap-2">
                <ArrowLeftIcon className="h-4 w-4" /> Continue Shopping
              </Link>
            </div>
          </div>

          {/* Order Summary */}
          <div className="lg:col-span-1">
            <div className="bg-gray-800/50 backdrop-blur-sm rounded-xl p-6 sticky top-24">
              <h2 className="text-xl font-bold mb-4">Order Summary</h2>
              
              <div className="space-y-3 mb-4">
                <div className="flex justify-between text-gray-300">
                  <span>Subtotal ({cart.items.reduce((sum, i) => sum + i.quantity, 0)} items)</span>
                  <span>{formatPrice(cart.total)}</span>
                </div>
                <div className="flex justify-between text-gray-300">
                  <span>Shipping</span>
                  <span className="text-green-500">Free</span>
                </div>
                <div className="border-t border-gray-700 pt-3 mt-3">
                  <div className="flex justify-between font-bold text-lg">
                    <span>Total</span>
                    <span className="text-indigo-400">{formatPrice(cart.total)}</span>
                  </div>
                </div>
              </div>
              
              <button onClick={handleProceedToCheckout} className="w-full btn-primary block text-center py-3">
                Proceed to Checkout
              </button>
              
              {!isAuthenticated && (
                <motion.div initial={{ opacity: 0, y: 10 }} animate={{ opacity: 1, y: 0 }} className="mt-3 p-3 bg-yellow-500/10 border border-yellow-500/30 rounded-lg flex items-start gap-2">
                  <UserCircleIcon className="h-5 w-5 text-yellow-400 flex-shrink-0 mt-0.5" />
                  <div className="flex-1">
                    <p className="text-yellow-400 text-sm font-medium">Login Required</p>
                    <p className="text-yellow-300/70 text-xs">Please login or create an account to complete your purchase</p>
                  </div>
                </motion.div>
              )}
            </div>
          </div>
        </div>
      </div>
      
      <AuthModal isOpen={isAuthModalOpen} onClose={() => { setIsAuthModalOpen(false); setPendingCheckout(false); }} onSuccess={handleAuthSuccess} />
    </>
  );
};

export default CartPage;