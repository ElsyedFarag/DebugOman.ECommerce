import React, { createContext, useContext, useState, useEffect, useCallback, useMemo } from "react";
import { useAuth } from "./AuthContext";
import toast from "react-hot-toast";

const WishlistContext = createContext(null);

export const WishlistProvider = ({ children }) => {
  const { isAuthenticated, user } = useAuth();
  const [wishlistItems, setWishlistItems] = useState([]);
  const [loading, setLoading] = useState(false);

  const getStorageKey = useCallback(() => {
    return isAuthenticated && user ? `favorites_${user.id}` : "favorites_guest";
  }, [isAuthenticated, user]);

  const loadWishlist = useCallback(() => {
    try {
      const storageKey = getStorageKey();
      const savedWishlist = localStorage.getItem(storageKey);
      const items = savedWishlist ? JSON.parse(savedWishlist) : [];
      setWishlistItems(items);
      return items;
    } catch (error) {
      console.error("Error loading wishlist:", error);
      setWishlistItems([]);
      return [];
    }
  }, [getStorageKey]);

  const saveWishlist = useCallback((items) => {
    try {
      const storageKey = getStorageKey();
      localStorage.setItem(storageKey, JSON.stringify(items));
      setWishlistItems(items);
      
      window.dispatchEvent(new CustomEvent("favoritesUpdated", { 
        detail: { count: items.length } 
      }));
      
      return true;
    } catch (error) {
      console.error("Error saving wishlist:", error);
      toast.error("Failed to save wishlist");
      return false;
    }
  }, [getStorageKey]);

  const addToWishlist = useCallback(async (product) => {
    if (!product || !product.id) {
      toast.error("Invalid product");
      return false;
    }

    setLoading(true);
    
    try {
      if (wishlistItems.some(item => item.id === product.id)) {
        toast.info("Item already in wishlist", { icon: "❤️" });
        return false;
      }
      
      const newItems = [...wishlistItems, product];
      const success = saveWishlist(newItems);
      
      if (success) {
        toast.success(`${product.name} added to wishlist!`, { icon: "❤️" });
        return true;
      }
      
      return false;
    } catch (error) {
      console.error("Error adding to wishlist:", error);
      toast.error("Failed to add to wishlist");
      return false;
    } finally {
      setLoading(false);
    }
  }, [wishlistItems, saveWishlist]);

  const removeFromWishlist = useCallback(async (productId) => {
    if (!productId) return false;
    
    setLoading(true);
    
    try {
      const itemToRemove = wishlistItems.find(item => item.id === productId);
      const newItems = wishlistItems.filter(item => item.id !== productId);
      const success = saveWishlist(newItems);
      
      if (success) {
        toast.success(`${itemToRemove?.name || "Item"} removed from wishlist`, { icon: "💔" });
        return true;
      }
      
      return false;
    } catch (error) {
      console.error("Error removing from wishlist:", error);
      toast.error("Failed to remove from wishlist");
      return false;
    } finally {
      setLoading(false);
    }
  }, [wishlistItems, saveWishlist]);

  const toggleWishlist = useCallback(async (product) => {
    if (!product || !product.id) return false;
    
    const isInWishlist = wishlistItems.some(item => item.id === product.id);
    
    if (isInWishlist) {
      return await removeFromWishlist(product.id);
    } else {
      return await addToWishlist(product);
    }
  }, [wishlistItems, addToWishlist, removeFromWishlist]);

  const isInWishlist = useCallback((productId) => {
    if (!productId) return false;
    return wishlistItems.some(item => item.id === productId);
  }, [wishlistItems]);

  const clearWishlist = useCallback(async () => {
    if (wishlistItems.length === 0) {
      toast.info("Wishlist is already empty");
      return false;
    }
    
    setLoading(true);
    
    try {
      const success = saveWishlist([]);
      if (success) {
        toast.success("Wishlist cleared successfully");
        return true;
      }
      return false;
    } catch (error) {
      console.error("Error clearing wishlist:", error);
      toast.error("Failed to clear wishlist");
      return false;
    } finally {
      setLoading(false);
    }
  }, [wishlistItems.length, saveWishlist]);

  useEffect(() => {
    loadWishlist();
  }, [isAuthenticated, user, loadWishlist]);

  useEffect(() => {
    const handleStorageChange = (e) => {
      const storageKey = getStorageKey();
      if (e.key === storageKey) {
        loadWishlist();
      }
    };
    
    window.addEventListener("storage", handleStorageChange);
    return () => window.removeEventListener("storage", handleStorageChange);
  }, [getStorageKey, loadWishlist]);

  const wishlistCount = useMemo(() => wishlistItems.length, [wishlistItems]);

  const contextValue = useMemo(() => ({
    wishlistItems,
    wishlistCount,
    loading,
    addToWishlist,
    removeFromWishlist,
    toggleWishlist,
    isInWishlist,
    clearWishlist,
    loadWishlist,
  }), [
    wishlistItems,
    wishlistCount,
    loading,
    addToWishlist,
    removeFromWishlist,
    toggleWishlist,
    isInWishlist,
    clearWishlist,
    loadWishlist,
  ]);

  return (
    <WishlistContext.Provider value={contextValue}>
      {children}
    </WishlistContext.Provider>
  );
};

export const useWishlist = () => {
  const context = useContext(WishlistContext);
  if (!context) {
    throw new Error("useWishlist must be used within WishlistProvider");
  }
  return context;
};