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
        items: action.payload.items || [],
        total: action.payload.total || 0,
        synced: true,
        isLoading: false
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
      
      const newTotal = newItems.reduce((sum, item) => sum + (item.price * item.quantity), 0);
      
      return {
        ...state,
        items: newItems,
        total: newTotal,
        synced: false,
        isLoading: false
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
        isLoading: false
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
        isLoading: false
      };
    }
    
    case "ROLLBACK_QUANTITY": {
      const productId = action.payload.productId;
      const variantId = action.payload.variantId || 0;
      const oldQuantity = action.payload.oldQuantity;
      
      const newItems = state.items.map(item =>
        item.productId === productId && (item.variantId || 0) === variantId
          ? { ...item, quantity: oldQuantity }
          : item
      );
      
      const newTotal = newItems.reduce((sum, item) => sum + (item.price * item.quantity), 0);
      return {
        ...state,
        items: newItems,
        total: newTotal,
        synced: false,
        isLoading: false
      };
    }
    
    case "CLEAR_CART":
      return {
        ...state,
        items: [],
        total: 0,
        synced: true,
        isLoading: false
      };
    
    case "SET_LOADING":
      return {
        ...state,
        isLoading: action.payload
      };
    
    default:
      return state;
  }
};

export const CartProvider = ({ children }) => {
  const { user, isAuthenticated } = useAuth();
  const [savedCart, setSavedCart] = useLocalStorage("cart", { items: [] });
  const isSyncing = useRef(false);
  const initialSyncDone = useRef(false);

  const initialState = useMemo(() => ({
    items: savedCart.items || [],
    total: (savedCart.items || []).reduce((sum, item) => sum + (item.price * (item.quantity || 1)), 0),
    synced: !isAuthenticated,
    isLoading: false
  }), [savedCart.items, isAuthenticated]);

  const [state, dispatch] = useReducer(cartReducer, initialState);

  // تحميل السلة من السيرفر عند تسجيل الدخول
  useEffect(() => {
    const loadCartFromServer = async () => {
      if (!isAuthenticated || !user || initialSyncDone.current || isSyncing.current) return;

      isSyncing.current = true;
      dispatch({ type: "SET_LOADING", payload: true });

      try {
        const serverCart = await cartApi.getCart();
        
        if (serverCart.items && serverCart.items.length > 0) {
          const formattedItems = serverCart.items.map(item => ({
            ...item,
            id: `${item.productId}_${item.variantId || 0}`,
            productId: item.id,
            variantId: item.variantId || 0
          }));
          dispatch({ type: "SET_CART", payload: { items: formattedItems, total: serverCart.total } });
        } else if (state.items.length > 0) {
          const syncData = {
            items: state.items.map(item => ({ 
              id: item.productId, 
              variantId: item.variantId,
              quantity: item.quantity 
            }))
          };
          await cartApi.syncCart(syncData);
          dispatch({ type: "SET_SYNCED" });
        }
        
        initialSyncDone.current = true;
      } catch (error) {
        console.error("Failed to load cart from server:", error);
      } finally {
        isSyncing.current = false;
        dispatch({ type: "SET_LOADING", payload: false });
      }
    };

    loadCartFromServer();
  }, [isAuthenticated, user]);

  // حفظ السلة محلياً للمستخدمين غير المسجلين
  useEffect(() => {
    if (!isAuthenticated && state.items.length > 0) {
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

  // إضافة منتج إلى السلة
  const addToCart = useCallback(async (product) => {
    if (!product?.productId && !product?.id) {
      toast.error("Invalid product");
      return;
    }
    
    const productId = product.productId || product.id;
    const variantId = product.variantId || 0;
    const quantity = product.quantity || 1;
    
    // تحديث الـ UI أولاً
    dispatch({ type: "ADD_TO_CART", payload: product });
    
    // مزامنة مع السيرفر
    try {
      await cartApi.addToCart(productId, variantId, quantity);
    } catch (error) {
      console.error("Failed to sync add to cart:", error);
      toast.error(error.message || "Failed to add to cart");
      // يمكن إعادة تحميل السلة من السيرفر هنا إذا أردت
    }
    
    toast.success(`${product.name}${product.variantName ? ` (${product.variantName})` : ''} added to cart!`);
  }, []);

  // إزالة منتج من السلة
  const removeFromCart = useCallback(async (productId, variantId = null) => {
    if (!productId) return;
    const finalVariantId = variantId || 0;
    
    const itemToRemove = state.items.find(item => 
      item.productId === productId && (item.variantId || 0) === finalVariantId
    );
    
    if (!itemToRemove) return;
    
    // تحديث الـ UI أولاً
    dispatch({ type: "REMOVE_FROM_CART", payload: { productId, variantId: finalVariantId } });
    
    // مزامنة مع السيرفر
    try {
      await cartApi.removeFromCart(productId, finalVariantId);
      toast.success(`${itemToRemove.name} removed from cart`);
    } catch (error) {
      console.error("Failed to sync remove from cart:", error);
      toast.error(error.message || "Failed to remove from cart");
      // إعادة تحميل السلة من السيرفر
      const serverCart = await cartApi.getCart();
      if (serverCart.items) {
        const formattedItems = serverCart.items.map(item => ({
          ...item,
          id: `${item.productId}_${item.variantId || 0}`,
          productId: item.id,
          variantId: item.variantId || 0
        }));
        dispatch({ type: "SET_CART", payload: { items: formattedItems, total: serverCart.total } });
      }
    }
  }, [state.items]);

  // ✅ تحديث كمية منتج - مع عرض رسالة الخطأ من السيرفر
  const updateQuantity = useCallback(async (productId, variantId = null, quantity) => {
    if (quantity < 1 || !productId) return;
    
    const finalVariantId = variantId || 0;
    
    const item = state.items.find(item => 
      item.productId === productId && 
      (item.variantId || 0) === finalVariantId
    );
    
    if (!item) return;
    
    // حفظ الكمية القديمة للرجوع إليها في حالة الفشل
    const oldQuantity = item.quantity;
    
    // التحقق من الكمية المتاحة محلياً أولاً
    if (quantity > item.stock) {
      toast.error(`Only ${item.stock} items available`);
      return;
    }
    
    // تحديث الـ UI أولاً (optimistic update)
    dispatch({ type: "UPDATE_QUANTITY", payload: { productId, variantId: finalVariantId, quantity } });
    
    // محاولة المزامنة مع السيرفر
    try {
      await cartApi.updateCartItem(productId, finalVariantId, quantity);
    } catch (error) {
      // عرض رسالة الخطأ من السيرفر
      const errorMessage = error.message || "Failed to update quantity";
      toast.error(errorMessage);
      
      // الرجوع إلى الكمية القديمة
      dispatch({ type: "ROLLBACK_QUANTITY", payload: { productId, variantId: finalVariantId, oldQuantity } });
    }
  }, [state.items]);

  // تفريغ السلة بالكامل
  const clearCart = useCallback(async () => {
    if (state.items.length === 0) {
      toast.info("Cart is already empty");
      return;
    }
    
    // تحديث الـ UI أولاً
    dispatch({ type: "CLEAR_CART" });
    
    // مسح localStorage
    localStorage.removeItem("cart");
    
    // مزامنة مع السيرفر
    try {
      await cartApi.clearCart();
      toast.success("Cart cleared successfully");
    } catch (error) {
      console.error("Failed to clear cart:", error);
      toast.error("Failed to clear cart");
    }
  }, [state.items.length]);

  const cartCount = useMemo(() => state.items.reduce((sum, item) => sum + (item.quantity || 0), 0), [state.items]);
  const cartTotal = useMemo(() => state.total, [state.total]);

  const contextValue = useMemo(() => ({
    cart: { items: state.items, total: state.total, synced: state.synced },
    addToCart, 
    removeFromCart, 
    updateQuantity, 
    clearCart,
    cartCount, 
    cartTotal, 
    isSynced: state.synced,
    isLoading: state.isLoading
  }), [state.items, state.total, state.synced, state.isLoading, addToCart, removeFromCart, updateQuantity, clearCart, cartCount, cartTotal]);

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