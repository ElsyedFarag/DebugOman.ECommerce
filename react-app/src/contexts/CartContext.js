import React, { createContext, useContext, useReducer, useCallback, useEffect, useMemo, useRef } from "react";
import toast from "react-hot-toast";
import { useLocalStorage } from "../hooks/useLocalStorage";

const CartContext = createContext(null);

const cartReducer = (state, action) => {
  switch (action.type) {
    case "ADD_TO_CART": {
      const existingItem = state.items.find(item => item.id === action.payload.id);
      let newItems;
      
      if (existingItem) {
        newItems = state.items.map(item =>
          item.id === action.payload.id
            ? { ...item, quantity: Math.min(item.quantity + 1, item.stock || 99) }
            : item
        );
      } else {
        newItems = [...state.items, { ...action.payload, quantity: 1 }];
      }
      
      const newTotal = newItems.reduce((sum, item) => sum + item.price * item.quantity, 0);
      return { 
        items: newItems, 
        total: newTotal, 
        lastAction: { type: "ADD_TO_CART", productName: action.payload.name }
      };
    }
    
    case "REMOVE_FROM_CART": {
      const newItems = state.items.filter(item => item.id !== action.payload);
      const newTotal = newItems.reduce((sum, item) => sum + item.price * item.quantity, 0);
      return { 
        items: newItems, 
        total: newTotal, 
        lastAction: { type: "REMOVE_FROM_CART", productName: null }
      };
    }
    
    case "UPDATE_QUANTITY": {
      const newItems = state.items.map(item =>
        item.id === action.payload.id
          ? { ...item, quantity: Math.max(1, Math.min(action.payload.quantity, item.stock || 99)) }
          : item
      );
      const newTotal = newItems.reduce((sum, item) => sum + item.price * item.quantity, 0);
      return { 
        items: newItems, 
        total: newTotal, 
        lastAction: { type: "UPDATE_QUANTITY", productName: null }
      };
    }
    
    case "CLEAR_CART":
      return { 
        items: [], 
        total: 0, 
        lastAction: { type: "CLEAR_CART", productName: null }
      };
    
    default:
      return state;
  }
};

export const CartProvider = ({ children }) => {
  const [savedCart, setSavedCart] = useLocalStorage("cart", { items: [] });
  const lastToastTime = useRef({});
  
  const initialState = useMemo(() => ({
    items: savedCart.items || [],
    total: (savedCart.items || []).reduce((sum, item) => sum + (item.price * (item.quantity || 1)), 0),
    lastAction: null,
  }), [savedCart.items]);
  
  const [state, dispatch] = useReducer(cartReducer, initialState);

  useEffect(() => {
    if (!state.lastAction) return;
    
    const now = Date.now();
    const toastKey = `${state.lastAction.type}_${state.lastAction.productName || ''}`;
    
    if (!lastToastTime.current[toastKey] || now - lastToastTime.current[toastKey] > 1000) {
      lastToastTime.current[toastKey] = now;
      
      switch (state.lastAction.type) {
        case "ADD_TO_CART":
          toast.success(`${state.lastAction.productName} added to cart 🎉`, { duration: 1500 });
          break;
        case "REMOVE_FROM_CART":
          toast.success("Item removed from cart 🗑️", { duration: 1000 });
          break;
        case "CLEAR_CART":
          toast.success("Cart cleared 🧹", { duration: 1000 });
          break;
        default:
          break;
      }
    }
  }, [state.lastAction]);

  useEffect(() => {
    setSavedCart({ items: state.items });
  }, [state.items, setSavedCart]);

  const addToCart = useCallback((product) => {
    if (!product?.id) {
      toast.error("Invalid product");
      return;
    }
    dispatch({ type: "ADD_TO_CART", payload: product });
  }, []);

  const removeFromCart = useCallback((id) => {
    if (!id) return;
    dispatch({ type: "REMOVE_FROM_CART", payload: id });
  }, []);

  const updateQuantity = useCallback((id, quantity) => {
    if (quantity < 1 || !id) return;
    dispatch({ type: "UPDATE_QUANTITY", payload: { id, quantity } });
  }, []);

  const clearCart = useCallback(() => {
    if (state.items.length === 0) {
      toast.info("Cart is already empty");
      return;
    }
    dispatch({ type: "CLEAR_CART" });
  }, [state.items.length]);

  const cartCount = useMemo(() => state.items.reduce((sum, item) => sum + item.quantity, 0), [state.items]);
  const cartTotal = useMemo(() => state.total, [state.total]);

  const contextValue = useMemo(() => ({
    cart: { items: state.items, total: state.total },
    addToCart,
    removeFromCart,
    updateQuantity,
    clearCart,
    cartCount,
    cartTotal,
  }), [state.items, state.total, addToCart, removeFromCart, updateQuantity, clearCart, cartCount, cartTotal]);

  return (
    <CartContext.Provider value={contextValue}>
      {children}
    </CartContext.Provider>
  );
};

export const useCart = () => {
  const context = useContext(CartContext);
  if (!context) {
    throw new Error("useCart must be used within CartProvider");
  }
  return context;
};