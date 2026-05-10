// src/contexts/CartContext.jsx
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
      const productId = action.payload.productId || action.payload.id;
      const variantId = action.payload.variantId || 0;
      
      const existingItem = state.items.find(item => 
        item.productId === productId && 
        (item.variantId || 0) === variantId
      );
      
      let newItems;
      const itemPrice = action.payload.price;
      const newQuantity = (existingItem?.quantity || 0) + (action.payload.quantity || 1);
      const maxStock = action.payload.stock || 99;
      
      if (existingItem) {
        newItems = state.items.map(item =>
          item.productId === productId && (item.variantId || 0) === variantId
            ? { ...item, quantity: Math.min(newQuantity, maxStock) }
            : item
        );
      } else {
        newItems = [...state.items, { 
          id: `${productId}_${variantId}`,
          productId: productId,
          name: action.payload.name,
          price: itemPrice,
          image: action.payload.image,
          category: action.payload.category || "Uncategorized",
          stock: maxStock,
          sku: action.payload.sku,
          variantId: variantId,
          variantName: action.payload.variantName || null,
          variantSku: action.payload.variantSku || null,
          quantity: action.payload.quantity || 1,
          hasDiscount: action.payload.hasDiscount || false,
          discountedPrice: action.payload.discountedPrice,
          discountPercentage: action.payload.discountPercentage
        }];
      }
      
      const newTotal = newItems.reduce((sum, item) => {
        return sum + (item.price * item.quantity);
      }, 0);
      
      return {
        ...state,
        items: newItems,
        total: newTotal,
        synced: false,
        lastAction: { type: "ADD_TO_CART", productName: action.payload.name, variantName: action.payload.variantName }
      };
    }
    
    case "REMOVE_FROM_CART": {
      const productId = action.payload.productId;
      const variantId = action.payload.variantId || 0;
      
      const newItems = state.items.filter(item => 
        !(item.productId === productId && (item.variantId || 0) === variantId)
      );
      const newTotal = newItems.reduce((sum, item) => sum + (item.price * item.quantity), 0);
      return {
        ...state,
        items: newItems,
        total: newTotal,
        synced: false,
        lastAction: { type: "REMOVE_FROM_CART", productName: null }
      };
    }
    
    case "UPDATE_QUANTITY": {
      const productId = action.payload.productId;
      const variantId = action.payload.variantId || 0;
      const newQuantity = Math.max(1, action.payload.quantity);
      
      const itemToUpdate = state.items.find(item => 
        item.productId === productId && (item.variantId || 0) === variantId
      );
      
      if (!itemToUpdate) return state;
      
      const maxStock = itemToUpdate.stock || 99;
      const finalQuantity = Math.min(newQuantity, maxStock);
      
      const newItems = state.items.map(item =>
        item.productId === productId && (item.variantId || 0) === variantId
          ? { ...item, quantity: finalQuantity }
          : item
      );
      
      const newTotal = newItems.reduce((sum, item) => sum + (item.price * item.quantity), 0);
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
  const isSyncing = useRef(false);

  const initialState = useMemo(() => ({
    items: savedCart.items || [],
    total: (savedCart.items || []).reduce((sum, item) => sum + (item.price * (item.quantity || 1)), 0),
    synced: !isAuthenticated,
    lastAction: null,
  }), [savedCart.items, isAuthenticated]);

  const [state, dispatch] = useReducer(cartReducer, initialState);

  // مزامنة السلة مع الخادم
  useEffect(() => {
    const syncCartWithServer = async () => {
      if (!isAuthenticated || !user || isSyncing.current) return;

      isSyncing.current = true;
      
      try {
        if (state.items.length > 0 && !state.synced) {
          const syncData = {
            items: state.items.map(item => ({ 
              id: item.productId, 
              variantId: item.variantId,
              quantity: item.quantity 
            }))
          };
          
          const result = await cartApi.syncCart(syncData);
          
          if (result.items) {
            const formattedItems = result.items.map(item => ({
              ...item,
              id: `${item.productId}_${item.variantId || 0}`,
              productId: item.id,
              variantId: item.variantId || 0
            }));
            dispatch({ type: "SET_CART", payload: { items: formattedItems, total: result.total } });
            toast.success("Cart synchronized with your account");
          }
        } else if (state.items.length === 0) {
          const result = await cartApi.getCart();
          if (result.items && result.items.length > 0) {
            const formattedItems = result.items.map(item => ({
              ...item,
              id: `${item.productId}_${item.variantId || 0}`,
              productId: item.id,
              variantId: item.variantId || 0
            }));
            dispatch({ type: "SET_CART", payload: { items: formattedItems, total: result.total } });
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

  // حفظ السلة محلياً للمستخدمين غير المسجلين
  useEffect(() => {
    if (!isAuthenticated) {
      const cartToSave = {
        items: state.items.map(item => ({
          productId: item.productId,
          variantId: item.variantId,
          name: item.name,
          price: item.price,
          image: item.image,
          category: item.category,
          stock: item.stock,
          sku: item.sku,
          variantName: item.variantName,
          quantity: item.quantity
        }))
      };
      setSavedCart(cartToSave);
    }
  }, [state.items, isAuthenticated, setSavedCart]);

  // مزامنة الإجراءات مع الخادم
  const syncToServer = useCallback(async (action, payload) => {
    if (!isAuthenticated) return true;

    try {
      switch (action) {
        case "ADD_TO_CART":
          await cartApi.addToCart(payload.productId, payload.variantId, payload.quantity);
          break;
        case "REMOVE_FROM_CART":
          await cartApi.removeFromCart(payload.productId, payload.variantId);
          break;
        case "UPDATE_QUANTITY":
          await cartApi.updateCartItem(payload.productId, payload.variantId, payload.quantity);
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
    if (!product?.productId && !product?.id) {
      toast.error("Invalid product");
      return;
    }
    
    const productId = product.productId || product.id;
    const variantId = product.variantId || 0;
    const quantity = product.quantity || 1;
    
    dispatch({ type: "ADD_TO_CART", payload: product });
    await syncToServer("ADD_TO_CART", { productId, variantId, quantity });
  }, [syncToServer]);

  const removeFromCart = useCallback(async (productId, variantId = null) => {
    if (!productId) return;
    const finalVariantId = variantId || 0;
    dispatch({ type: "REMOVE_FROM_CART", payload: { productId, variantId: finalVariantId } });
    await syncToServer("REMOVE_FROM_CART", { productId, variantId: finalVariantId });
  }, [syncToServer]);

  const updateQuantity = useCallback(async (productId, variantId = null, quantity) => {
    if (quantity < 1 || !productId) return;
    
    const finalVariantId = variantId || 0;
    
    // البحث عن العنصر في السلة المحلية
    const item = state.items.find(item => 
      item.productId === productId && 
      (item.variantId || 0) === finalVariantId
    );
    
    if (!item) return;
    
    // التحقق من الكمية المتاحة
    if (quantity > item.stock) {
      toast.error(`Only ${item.stock} items available`);
      return;
    }
    
    dispatch({ type: "UPDATE_QUANTITY", payload: { productId, variantId: finalVariantId, quantity } });
    
    // مزامنة مع الخادم فقط إذا كان المستخدم مسجل دخول
    if (isAuthenticated) {
      try {
        await cartApi.updateCartItem(productId, finalVariantId, quantity);
      } catch (error) {
        console.error("Failed to sync update quantity:", error);
        toast.error("Failed to update cart on server");
      }
    }
  }, [state.items, isAuthenticated]);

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
    cart: { items: state.items, total: state.total, synced: state.synced },
    addToCart, removeFromCart, updateQuantity, clearCart,
    cartCount, cartTotal, isSynced: state.synced
  }), [state.items, state.total, state.synced, addToCart, removeFromCart, updateQuantity, clearCart, cartCount, cartTotal]);

  return (
    <CartContext.Provider value={contextValue}>
      {children}
    </CartContext.Provider>
  );
};

export const useCart = () => {
  const context = useContext(CartContext);
  if (!context) throw new Error("useCart must be used within CartProvider");
  return context;
};