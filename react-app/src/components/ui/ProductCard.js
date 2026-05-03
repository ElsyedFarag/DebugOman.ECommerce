import React, { useState, useRef } from "react";
import { Link } from "react-router-dom";
import { motion } from "framer-motion";
import { ShoppingCartIcon, StarIcon } from "@heroicons/react/24/solid";
import { useCart } from "../../contexts/CartContext";

const ProductCard = ({ product, index = 0 }) => {
  const { addToCart } = useCart();
  const [isHovered, setIsHovered] = useState(false);
  const isAddingRef = useRef(false);

  if (!product) return null;

  const formatPrice = (price) => {
    return new Intl.NumberFormat("en-US", {
      style: "currency",
      currency: "USD",
    }).format(price);
  };

  const handleAddToCart = (e) => {
    e.preventDefault();
    // Prevent duplicate adding
    if (isAddingRef.current) return;
    
    isAddingRef.current = true;
    addToCart(product);
    
    // Reset after a second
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
      className="card card-hover group max-w-full w-full"
    >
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
          {product.stock < 20 && (
            <div className="absolute top-2 right-2 bg-red-600/90 backdrop-blur-sm text-xs px-2 py-1 rounded-full animate-pulse">
              ⚡ Only {product.stock} left
            </div>
          )}
          {product.rating >= 4.8 && (
            <div className="absolute bottom-2 left-2 bg-yellow-500/90 backdrop-blur-sm text-xs px-2 py-1 rounded-full">
              ⭐ Best Seller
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
            {product.reviews || 124} reviews
          </span>
        </div>

        <p className="text-sm text-gray-400 mb-3 line-clamp-2">
          {product.description}
        </p>

        <div className="flex items-center justify-between">
          <div>
            <span className="text-2xl font-bold text-indigo-400">
              {formatPrice(product.price)}
            </span>
            {product.oldPrice && (
              <span className="text-sm text-gray-500 line-through ml-2">
                {formatPrice(product.oldPrice)}
              </span>
            )}
            {product.price > 100 && (
              <div className="text-xs text-green-500 mt-1">
                🚚 Free Shipping
              </div>
            )}
          </div>

          <motion.button
            whileHover={{ scale: 1.1 }}
            whileTap={{ scale: 0.9 }}
            onClick={handleAddToCart}
            disabled={isAddingRef.current}
            className="bg-gradient-to-r from-indigo-600 to-purple-600 hover:from-indigo-500 hover:to-purple-500 text-white p-2.5 rounded-lg transition-all duration-200 shadow-lg disabled:opacity-50 disabled:cursor-not-allowed"
          >
            <ShoppingCartIcon className="h-5 w-5" />
          </motion.button>
        </div>
      </div>
    </motion.div>
  );
};

export default ProductCard;