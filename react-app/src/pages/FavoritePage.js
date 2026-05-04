import React, { useState, useEffect } from "react";
import { Link } from "react-router-dom";
import { motion, AnimatePresence } from "framer-motion";
import { useAuth } from "../contexts/AuthContext";
import { useCart } from "../contexts/CartContext";
import { products } from "../data/products";
import {
  HeartIcon as HeartSolidIcon,
  ShoppingCartIcon,
  TrashIcon,
  StarIcon,
} from "@heroicons/react/24/solid";
import {
  HeartIcon as HeartOutlineIcon,
  ArrowLeftIcon,
  ShoppingBagIcon,
} from "@heroicons/react/24/outline";
import toast from "react-hot-toast";

const FavoritePage = () => {
  const { isAuthenticated, user } = useAuth();
  const { addToCart } = useCart();
  const [favorites, setFavorites] = useState([]);
  const [isLoading, setIsLoading] = useState(true);
  const [addingToCart, setAddingToCart] = useState(null);

  useEffect(() => {
    const loadFavorites = () => {
      setIsLoading(true);
      try {
        if (isAuthenticated && user) {
          const storageKey = `favorites_${user.id}`;
          const savedFavorites = localStorage.getItem(storageKey);
          if (savedFavorites) {
            const favoriteIds = JSON.parse(savedFavorites);
            const favoriteProducts = products.filter(product => favoriteIds.includes(product.id));
            setFavorites(favoriteProducts);
          } else {
            setFavorites([]);
          }
        } else {
          const savedFavorites = localStorage.getItem("favorites_guest");
          if (savedFavorites) {
            const favoriteIds = JSON.parse(savedFavorites);
            const favoriteProducts = products.filter(product => favoriteIds.includes(product.id));
            setFavorites(favoriteProducts);
          } else {
            setFavorites([]);
          }
        }
      } catch (error) {
        console.error("Error loading favorites:", error);
        toast.error("Failed to load favorites");
      } finally {
        setIsLoading(false);
      }
    };

    loadFavorites();
  }, [isAuthenticated, user]);

  const saveFavorites = (favoriteProducts) => {
    const favoriteIds = favoriteProducts.map(p => p.id);
    if (isAuthenticated && user) {
      localStorage.setItem(`favorites_${user.id}`, JSON.stringify(favoriteIds));
    } else {
      localStorage.setItem("favorites_guest", JSON.stringify(favoriteIds));
    }
  };

  const removeFromFavorites = (productId) => {
    const updatedFavorites = favorites.filter(p => p.id !== productId);
    setFavorites(updatedFavorites);
    saveFavorites(updatedFavorites);
    toast.success("Removed from favorites", { icon: "💔", style: { background: "#1f2937", color: "#fff" } });
  };

  const handleAddToCart = (product) => {
    setAddingToCart(product.id);
    addToCart(product);
    toast.success(`${product.name} added to cart!`, { icon: "🛒", style: { background: "#1f2937", color: "#fff" } });
    setTimeout(() => setAddingToCart(null), 500);
  };

  const addAllToCart = () => {
    favorites.forEach(product => addToCart(product));
    toast.success(`${favorites.length} items added to cart!`, { icon: "🛒" });
  };

  const clearAllFavorites = () => {
    if (window.confirm("Are you sure you want to remove all items from favorites?")) {
      setFavorites([]);
      saveFavorites([]);
      toast.success("All favorites cleared", { icon: "🗑️" });
    }
  };

  const formatPrice = (price) => {
    return new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" }).format(price);
  };

  if (!isLoading && favorites.length === 0) {
    return (
      <div className="max-w-7xl mx-auto px-4 py-16 text-center pb-32 md:pb-16">
        <motion.div initial={{ scale: 0, opacity: 0 }} animate={{ scale: 1, opacity: 1 }} transition={{ type: "spring", duration: 0.5 }}>
          <HeartOutlineIcon className="h-32 w-32 mx-auto text-gray-600 mb-6" />
        </motion.div>
        <h2 className="text-3xl font-bold mb-4 gradient-text">Your Favorites List is Empty</h2>
        <p className="text-gray-400 mb-8 max-w-md mx-auto">
          {isAuthenticated ? "You haven't added any products to your favorites yet." : "Sign in to save your favorite products!"}
        </p>
        <div className="flex flex-col sm:flex-row gap-4 justify-center">
          <Link to="/products" className="btn-primary inline-flex items-center gap-2 px-6 py-3">
            <ShoppingBagIcon className="h-5 w-5" /> Browse Products
          </Link>
        </div>
      </div>
    );
  }

  if (isLoading) {
    return (
      <div className="max-w-7xl mx-auto px-4 py-32 text-center">
        <div className="spinner mx-auto mb-4"></div>
        <p className="text-gray-400">Loading your favorites...</p>
      </div>
    );
  }

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 pb-24 md:pb-8">
      <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4 mb-8">
        <div>
          <div className="flex items-center gap-3 mb-2">
            <HeartSolidIcon className="h-8 w-8 text-red-500" />
            <h1 className="text-3xl font-bold gradient-text">My Favorites</h1>
          </div>
          <p className="text-gray-400">You have <span className="text-red-400 font-semibold">{favorites.length}</span> items in your favorites</p>
        </div>
        
        {favorites.length > 0 && (
          <div className="flex gap-3">
            <button onClick={addAllToCart} className="btn-primary inline-flex items-center gap-2 px-4 py-2 text-sm">
              <ShoppingCartIcon className="h-4 w-4" /> Add All to Cart
            </button>
            <button onClick={clearAllFavorites} className="btn-outline inline-flex items-center gap-2 px-4 py-2 text-sm text-red-400 hover:text-red-300">
              <TrashIcon className="h-4 w-4" /> Clear All
            </button>
          </div>
        )}
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-6">
        <AnimatePresence>
          {favorites.map((product, index) => (
            <motion.div key={product.id} initial={{ opacity: 0, scale: 0.9 }} animate={{ opacity: 1, scale: 1 }} exit={{ opacity: 0, scale: 0.8 }} transition={{ delay: index * 0.05 }} className="card card-hover group relative">
              <button onClick={() => removeFromFavorites(product.id)} className="absolute top-3 right-3 z-10 bg-red-500/20 hover:bg-red-500/40 p-2 rounded-full transition-all duration-300 hover:scale-110">
                <HeartSolidIcon className="h-5 w-5 text-red-500" />
              </button>

              <Link to={`/product/${product.id}`}>
                <div className="relative overflow-hidden h-64">
                  <img src={product.image} alt={product.name} className="w-full h-full object-cover transition-transform duration-500 group-hover:scale-110" />
                  <div className="absolute inset-0 bg-gradient-to-t from-gray-900 via-transparent to-transparent opacity-0 group-hover:opacity-100 transition-opacity duration-300" />
                  {product.stock < 10 && product.stock > 0 && <span className="absolute bottom-3 left-3 bg-orange-500 text-white text-xs px-2 py-1 rounded-full">Only {product.stock} left</span>}
                  {product.stock === 0 && <span className="absolute bottom-3 left-3 bg-red-500 text-white text-xs px-2 py-1 rounded-full">Out of Stock</span>}
                </div>
              </Link>

              <div className="p-4">
                <Link to={`/product/${product.id}`}>
                  <h3 className="font-semibold text-lg mb-1 hover:text-indigo-400 transition-colors line-clamp-1">{product.name}</h3>
                </Link>
                <p className="text-sm text-gray-400 mb-2">{product.category}</p>
                <div className="flex items-center gap-2 mb-3">
                  <div className="flex text-yellow-400">
                    {[...Array(5)].map((_, i) => (<StarIcon key={i} className={`h-4 w-4 ${i < Math.floor(product.rating) ? "text-yellow-400" : "text-gray-600"}`} />))}
                  </div>
                  <span className="text-xs text-gray-400">({product.rating})</span>
                </div>
                <div className="flex items-center justify-between">
                  <div><span className="text-2xl font-bold text-indigo-400">{formatPrice(product.price)}</span>
                  {product.oldPrice && <span className="text-sm text-gray-500 line-through ml-2">{formatPrice(product.oldPrice)}</span>}</div>
                  <button onClick={() => handleAddToCart(product)} disabled={addingToCart === product.id || product.stock === 0} className="bg-indigo-600 hover:bg-indigo-700 text-white p-2 rounded-lg transition-all duration-300 hover:scale-110 disabled:opacity-50">
                    {addingToCart === product.id ? <div className="spinner-sm w-5 h-5"></div> : <ShoppingCartIcon className="h-5 w-5" />}
                  </button>
                </div>
              </div>
            </motion.div>
          ))}
        </AnimatePresence>
      </div>

      <div className="mt-12 text-center">
        <Link to="/products" className="inline-flex items-center gap-2 text-gray-400 hover:text-indigo-400 transition-colors">
          <ArrowLeftIcon className="h-4 w-4" /> Continue Shopping
        </Link>
      </div>
    </div>
  );
};

export default FavoritePage;