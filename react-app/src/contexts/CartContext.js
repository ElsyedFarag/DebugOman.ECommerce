import React, { createContext, useContext, useReducer, useCallback, useEffect, useMemo, useRef } from "react";
import toast from "react-hot-toast";
import { useLocalStorage } from "../hooks/useLocalStorage";
import { useAuth } from "./AuthContext";
import cartApi from "../api/cartApi";

const CartContext = createContext(null);

const cartReducer = (state, action) => {
  switch (action.type) {
    case "SET_CART":
      return {
        ...state,
        items: action.payload.items,
        total: action.payload.total,
        synced: true
      };

    case "ADD_TO_CART": {
      const existingItem = state.items.find(item => item.id === action.payload.id);
      let newItems;
      
      const itemPrice = action.payload.hasDiscount && action.payload.discountedPrice < action.payload.price 
        ? action.payload.discountedPrice 
        : action.payload.price;
      
      if (existingItem) {
        newItems = state.items.map(item =>
          item.id === action.payload.id
            ? { 
                ...item, 
                quantity: Math.min(item.quantity + 1, action.payload.stock || item.stock || 99)
              }
            : item
        );
      } else {
        newItems = [...state.items, { 
          ...action.payload, 
          quantity: 1,
          displayPrice: itemPrice,
          category: action.payload.category || "Uncategorized"
        }];
      }
      
      const newTotal = newItems.reduce((sum, item) => {
        const price = item.hasDiscount && item.discountedPrice < item.price 
          ? item.discountedPrice 
          : item.price;
        return sum + (price * item.quantity);
      }, 0);
      
      return {
        ...state,
        items: newItems,
        total: newTotal,
        synced: false,
        lastAction: { type: "ADD_TO_CART", productName: action.payload.name }
      };
    }
    
    case "REMOVE_FROM_CART": {
      const newItems = state.items.filter(item => item.id !== action.payload);
      const newTotal = newItems.reduce((sum, item) => {
        const price = item.hasDiscount && item.discountedPrice < item.price 
          ? item.discountedPrice 
          : item.price;
        return sum + (price * item.quantity);
      }, 0);
      return {
        ...state,
        items: newItems,
        total: newTotal,
        synced: false,
        lastAction: { type: "REMOVE_FROM_CART", productName: null }
      };
    }
    
    case "UPDATE_QUANTITY": {
      const newItems = state.items.map(item =>
        item.id === action.payload.id
          ? { ...item, quantity: Math.max(1, Math.min(action.payload.quantity, item.stock || 99)) }
          : item
      );
      const newTotal = newItems.reduce((sum, item) => {
        const price = item.hasDiscount && item.discountedPrice < item.price 
          ? item.discountedPrice 
          : item.price;
        return sum + (price * item.quantity);
      }, 0);
      return {
        ...state,
        items: newItems,
        total: newTotal,
        synced: false,
        lastAction: { type: "UPDATE_QUANTITY", productName: null }
      };
    }
    
    case "CLEAR_CART":
      return {
        ...state,
        items: [],
        total: 0,
        synced: false,
        lastAction: { type: "CLEAR_CART", productName: null }
      };
    
    case "SET_SYNCED":
      return {
        ...state,
        synced: true
      };
    
    default:
      return state;
  }
};

export const CartProvider = ({ children }) => {
  const { user, isAuthenticated } = useAuth();
  const [savedCart, setSavedCart] = useLocalStorage("cart", { items: [] });
  const lastToastTime = useRef({});
  const isSyncing = useRef(false);

  const initialState = useMemo(() => ({
    items: savedCart.items || [],
    total: (savedCart.items || []).reduce((sum, item) => {
      const price = item.hasDiscount && item.discountedPrice < item.price 
        ? item.discountedPrice 
        : item.price;
      return sum + (price * (item.quantity || 1));
    }, 0),
    synced: !isAuthenticated,
    lastAction: null,
  }), [savedCart.items, isAuthenticated]);

  const [state, dispatch] = useReducer(cartReducer, initialState);

  useEffect(() => {
    const syncCartWithServer = async () => {
      if (!isAuthenticated || !user || isSyncing.current) return;

      isSyncing.current = true;
      
      try {
        if (state.items.length > 0 && !state.synced) {
          const syncData = {
            items: state.items.map(item => ({
              id: item.id,
              quantity: item.quantity
            }))
          };
          
          const result = await cartApi.syncCart(syncData);
          
          if (result.items) {
            dispatch({ 
              type: "SET_CART", 
              payload: { 
                items: result.items, 
                total: result.total 
              } 
            });
            toast.success("Cart synchronized with your account");
          }
        } else {
          const result = await cartApi.getCart();
          
          if (result.items) {
            dispatch({ 
              type: "SET_CART", 
              payload: { 
                items: result.items, 
                total: result.total 
              } 
            });
          }
        }
      } catch (error) {
        console.error("Failed to sync cart:", error);
      } finally {
        isSyncing.current = false;
      }
    };

    syncCartWithServer();
  }, [isAuthenticated, user]);

  useEffect(() => {
    if (!isAuthenticated) {
      setSavedCart({ items: state.items });
    }
  }, [state.items, isAuthenticated, setSavedCart]);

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

  const syncToServer = useCallback(async (action, payload) => {
    if (!isAuthenticated) return true;

    try {
      switch (action) {
        case "ADD_TO_CART":
          await cartApi.addToCart(payload.id, 1);
          break;
        case "REMOVE_FROM_CART":
          await cartApi.removeFromCart(payload);
          break;
        case "UPDATE_QUANTITY":
          await cartApi.updateCartItem(payload.id, payload.quantity);
          break;
        case "CLEAR_CART":
          await cartApi.clearCart();
          break;
      }
      return true;
    } catch (error) {
      console.error(`Failed to sync ${action} to server:`, error);
      return false;
    }
  }, [isAuthenticated]);

  const addToCart = useCallback(async (product) => {
    if (!product?.id) {
      toast.error("Invalid product");
      return;
    }
    
    dispatch({ type: "ADD_TO_CART", payload: product });
    await syncToServer("ADD_TO_CART", product);
  }, [syncToServer]);

  const removeFromCart = useCallback(async (id) => {
    if (!id) return;
    dispatch({ type: "REMOVE_FROM_CART", payload: id });
    await syncToServer("REMOVE_FROM_CART", id);
  }, [syncToServer]);

  const updateQuantity = useCallback(async (id, quantity) => {
    if (quantity < 1 || !id) return;
    dispatch({ type: "UPDATE_QUANTITY", payload: { id, quantity } });
    await syncToServer("UPDATE_QUANTITY", { id, quantity });
  }, [syncToServer]);

  const clearCart = useCallback(async () => {
    if (state.items.length === 0) {
      toast.info("Cart is already empty");
      return;
    }
    dispatch({ type: "CLEAR_CART" });
    await syncToServer("CLEAR_CART");
  }, [state.items.length, syncToServer]);

  const cartCount = useMemo(() => state.items.reduce((sum, item) => sum + item.quantity, 0), [state.items]);
  const cartTotal = useMemo(() => state.total, [state.total]);

  const contextValue = useMemo(() => ({
    cart: {
      items: state.items,
      total: state.total,
      synced: state.synced
    },
    addToCart,
    removeFromCart,
    updateQuantity,
    clearCart,
    cartCount,
    cartTotal,
    isSynced: state.synced
  }), [state.items, state.total, state.synced, addToCart, removeFromCart, updateQuantity, clearCart, cartCount, cartTotal]);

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