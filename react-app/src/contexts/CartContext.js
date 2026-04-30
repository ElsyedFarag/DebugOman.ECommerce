import React, { createContext, useContext, useReducer, useCallback, useEffect, useRef } from "react";
import toast from "react-hot-toast";
import { useLocalStorage } from "../hooks/useLocalStorage";

const CartContext = createContext();

const cartReducer = (state, action) => {
  switch (action.type) {
    case "ADD_TO_CART": {
      const existingItem = state.items.find(item => item.id === action.payload.id);
      let newItems;
      
      if (existingItem) {
        newItems = state.items.map(item =>
          item.id === action.payload.id
            ? { ...item, quantity: item.quantity + 1 }
            : item
        );
      } else {
        newItems = [...state.items, { ...action.payload, quantity: 1 }];
      }
      
      const newTotal = newItems.reduce((sum, item) => sum + item.price * item.quantity, 0);
      return { items: newItems, total: newTotal, actionType: action.type, productName: action.payload.name };
    }
    
    case "REMOVE_FROM_CART": {
      const newItems = state.items.filter(item => item.id !== action.payload);
      const newTotal = newItems.reduce((sum, item) => sum + item.price * item.quantity, 0);
      return { items: newItems, total: newTotal, actionType: action.type };
    }
    
    case "UPDATE_QUANTITY": {
      const newItems = state.items.map(item =>
        item.id === action.payload.id
          ? { ...item, quantity: Math.max(1, Math.min(item.stock || 99, action.payload.quantity)) }
          : item
      );
      const newTotal = newItems.reduce((sum, item) => sum + item.price * item.quantity, 0);
      return { items: newItems, total: newTotal, actionType: action.type };
    }
    
    case "CLEAR_CART":
      return { items: [], total: 0, actionType: action.type };
    
    default:
      return state;
  }
};

export const CartProvider = ({ children }) => {
  const [savedCart, setSavedCart] = useLocalStorage("cart", { items: [] });
  const lastToastTime = useRef({});
  
  const [state, dispatch] = useReducer(cartReducer, savedCart, (initial) => ({
    items: initial.items || [],
    total: (initial.items || []).reduce((sum, item) => sum + item.price * item.quantity, 0),
    actionType: null,
    productName: null,
  }));

  useEffect(() => {
    const now = Date.now();
    const toastKey = `${state.actionType}_${state.productName || ''}`;
    
    if (state.actionType && (!lastToastTime.current[toastKey] || now - lastToastTime.current[toastKey] > 1000)) {
      lastToastTime.current[toastKey] = now;
      
      switch (state.actionType) {
        case "ADD_TO_CART":
          toast.success(`${state.productName} added to cart 🎉`);
          break;
        case "REMOVE_FROM_CART":
          toast.success("Item removed from cart 🗑️");
          break;
        case "CLEAR_CART":
          toast.success("Cart cleared 🧹");
          break;
      }
    }
  }, [state.actionType, state.productName]);

  useEffect(() => {
    setSavedCart({ items: state.items });
  }, [state.items, setSavedCart]);

  const addToCart = useCallback((product) => {
    dispatch({ type: "ADD_TO_CART", payload: product });
  }, []);

  const removeFromCart = useCallback((id) => {
    dispatch({ type: "REMOVE_FROM_CART", payload: id });
  }, []);

  const updateQuantity = useCallback((id, quantity) => {
    dispatch({ type: "UPDATE_QUANTITY", payload: { id, quantity } });
  }, []);

  const clearCart = useCallback(() => {
    dispatch({ type: "CLEAR_CART" });
  }, []);

  const getCartCount = useCallback(() => {
    return state.items.reduce((sum, item) => sum + item.quantity, 0);
  }, [state.items]);

  const getCartTotal = useCallback(() => {
    return state.total;
  }, [state.total]);

  return (
    <CartContext.Provider value={{ 
      cart: { items: state.items, total: state.total },
      addToCart,
      removeFromCart,
      updateQuantity,
      clearCart,
      cartCount: getCartCount(),
      cartTotal: getCartTotal(),
    }}>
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