import React, { useState, useRef, useEffect } from "react";
import { Link } from "react-router-dom";
import { motion } from "framer-motion";
import { ShoppingCartIcon, StarIcon, HeartIcon as HeartSolidIcon } from "@heroicons/react/24/solid";
import { HeartIcon as HeartOutlineIcon } from "@heroicons/react/24/outline";
import { useCart } from "../../contexts/CartContext";
import { useAuth } from "../../contexts/AuthContext";
import toast from "react-hot-toast";

const ProductCard = ({ product, index = 0 }) => {
  const { addToCart } = useCart();
  const { isAuthenticated, user } = useAuth();
  const [isHovered, setIsHovered] = useState(false);
  const [isFavorite, setIsFavorite] = useState(false);
  const [isFavoriting, setIsFavoriting] = useState(false);
  const isAddingRef = useRef(false);

  useEffect(() => {
    const checkIfFavorite = () => {
      try {
        let favorites = [];
        if (isAuthenticated && user) {
          const savedFavorites = localStorage.getItem(`favorites_${user.id}`);
          favorites = savedFavorites ? JSON.parse(savedFavorites) : [];
        } else {
          const savedFavorites = localStorage.getItem("favorites_guest");
          favorites = savedFavorites ? JSON.parse(savedFavorites) : [];
        }
        setIsFavorite(favorites.includes(product?.id));
      } catch (error) {
        console.error("Error checking favorite status:", error);
      }
    };

    if (product) {
      checkIfFavorite();
    }
  }, [product?.id, isAuthenticated, user, product]);

  if (!product) return null;

  const toggleFavorite = (e) => {
    e.preventDefault();
    e.stopPropagation();
    
    if (isFavoriting || !product) return;
    
    setIsFavoriting(true);
    
    try {
      let favorites = [];
      const storageKey = isAuthenticated && user ? `favorites_${user.id}` : "favorites_guest";
      
      const savedFavorites = localStorage.getItem(storageKey);
      favorites = savedFavorites ? JSON.parse(savedFavorites) : [];
      
      if (isFavorite) {
        favorites = favorites.filter(id => id !== product.id);
        toast.success("Removed from favorites", {
          icon: "💔",
          duration: 1500,
          style: { background: "#1f2937", color: "#fff" },
        });
      } else {
        if (!favorites.includes(product.id)) {
          favorites.push(product.id);
          toast.success("Added to favorites", {
            icon: "❤️",
            duration: 1500,
            style: { background: "#1f2937", color: "#fff" },
          });
        }
      }
      
      localStorage.setItem(storageKey, JSON.stringify(favorites));
      setIsFavorite(!isFavorite);
      window.dispatchEvent(new Event("favoritesUpdated"));
      
    } catch (error) {
      console.error("Error toggling favorite:", error);
      toast.error("Failed to update favorites");
    } finally {
      setTimeout(() => {
        setIsFavoriting(false);
      }, 300);
    }
  };

  const formatPrice = (price) => {
    return new Intl.NumberFormat("en-US", {
      style: "currency",
      currency: "USD",
    }).format(price);
  };

  const handleAddToCart = (e) => {
    e.preventDefault();
    e.stopPropagation();
    if (isAddingRef.current || !product) return;
    
    isAddingRef.current = true;
    addToCart(product);
    
    setTimeout(() => {
      isAddingRef.current = false;
    }, 1000);
  };

  return (
    <motion.div
      initial={{ opacity: 0, y: 30 }}
      whileInView={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.5, delay: index * 0.05 }}
      viewport={{ once: true, margin: "-50px" }}
      onMouseEnter={() => setIsHovered(true)}
      onMouseLeave={() => setIsHovered(false)}
      className="card card-hover group max-w-full w-full relative"
    >
      <motion.button
        whileHover={{ scale: 1.1 }}
        whileTap={{ scale: 0.9 }}
        onClick={toggleFavorite}
        disabled={isFavoriting}
        className="absolute top-3 right-3 z-20 bg-gray-900/80 backdrop-blur-sm p-2 rounded-full transition-all duration-300 hover:bg-red-500/20 group/fav"
        style={{ zIndex: 20 }}
      >
        {isFavorite ? (
          <HeartSolidIcon className="h-5 w-5 text-red-500" />
        ) : (
          <HeartOutlineIcon className="h-5 w-5 text-gray-300 group-hover/fav:text-red-400 transition-colors" />
        )}
      </motion.button>

      <Link to={`/product/${product.id}`}>
        <div className="relative h-48 overflow-hidden rounded-t-xl">
          <motion.img
            src={product.image}
            alt={product.name}
            className="w-full h-full object-cover"
            animate={{ scale: isHovered ? 1.1 : 1 }}
            transition={{ duration: 0.5 }}
          />
          
          <div className="absolute top-2 left-2 bg-indigo-600/90 backdrop-blur-sm text-xs px-2 py-1 rounded-full">
            {product.category}
          </div>
          
          {product.stock < 20 && product.stock > 0 && (
            <div className="absolute top-2 right-12 bg-red-600/90 backdrop-blur-sm text-xs px-2 py-1 rounded-full animate-pulse">
              ⚡ Only {product.stock} left
            </div>
          )}
          
          {product.stock === 0 && (
            <div className="absolute inset-0 bg-black/60 flex items-center justify-center">
              <span className="bg-red-600 text-white px-3 py-1 rounded-full text-sm font-semibold">
                Out of Stock
              </span>
            </div>
          )}
          
          {product.rating >= 4.8 && (
            <div className="absolute bottom-2 left-2 bg-yellow-500/90 backdrop-blur-sm text-xs px-2 py-1 rounded-full">
              ⭐ Best Seller
            </div>
          )}

          {product.oldPrice && (
            <div className="absolute bottom-2 right-2 bg-green-600/90 backdrop-blur-sm text-xs px-2 py-1 rounded-full">
              🔥 Save {Math.round(((product.oldPrice - product.price) / product.oldPrice) * 100)}%
            </div>
          )}
        </div>
      </Link>

      <div className="p-4">
        <Link to={`/product/${product.id}`}>
          <h3 className="font-semibold text-lg mb-1 hover:text-indigo-400 transition-colors line-clamp-1">
            {product.name}
          </h3>
        </Link>

        <div className="flex items-center mb-2">
          <div className="flex text-yellow-400">
            {[...Array(5)].map((_, i) => (
              <StarIcon
                key={i}
                className={`h-4 w-4 ${i < Math.floor(product.rating) ? "text-yellow-400" : "text-gray-600"}`}
              />
            ))}
          </div>
          <span className="text-xs text-gray-400 ml-1">({product.rating})</span>
          <span className="text-xs text-green-500 ml-2">
            {product.reviews || Math.floor(Math.random() * 500) + 50} reviews
          </span>
        </div>

        <p className="text-sm text-gray-400 mb-3 line-clamp-2">
          {product.description}
        </p>

        <div className="flex items-center justify-between">
          <div>
            <div className="flex items-baseline gap-2">
              <span className="text-2xl font-bold text-indigo-400">
                {formatPrice(product.price)}
              </span>
              {product.oldPrice && (
                <span className="text-sm text-gray-500 line-through">
                  {formatPrice(product.oldPrice)}
                </span>
              )}
            </div>
            {product.price > 100 && (
              <div className="text-xs text-green-500 mt-1">🚚 Free Shipping</div>
            )}
            {product.price < 25 && (
              <div className="text-xs text-blue-500 mt-1">💰 Budget Friendly</div>
            )}
          </div>

          <motion.button
            whileHover={{ scale: 1.1 }}
            whileTap={{ scale: 0.9 }}
            onClick={handleAddToCart}
            disabled={isAddingRef.current || product.stock === 0}
            className={`bg-gradient-to-r from-indigo-600 to-purple-600 hover:from-indigo-500 hover:to-purple-500 text-white p-2.5 rounded-lg transition-all duration-200 shadow-lg disabled:opacity-50 disabled:cursor-not-allowed ${
              product.stock === 0 ? "opacity-50 cursor-not-allowed" : ""
            }`}
          >
            {isAddingRef.current ? (
              <div className="spinner-sm w-5 h-5"></div>
            ) : (
              <ShoppingCartIcon className="h-5 w-5" />
            )}
          </motion.button>
        </div>

        {isHovered && product.stock > 0 && (
          <motion.div
            initial={{ opacity: 0, y: 10 }}
            animate={{ opacity: 1, y: 0 }}
            className="absolute inset-x-0 bottom-0 bg-gradient-to-t from-gray-900 via-gray-900/90 to-transparent p-4 rounded-b-xl"
          >
            <Link
              to={`/product/${product.id}`}
              className="block text-center text-indigo-400 hover:text-indigo-300 text-sm font-semibold"
            >
              Quick View →
            </Link>
          </motion.div>
        )}
      </div>
    </motion.div>
  );
};

export default ProductCard;