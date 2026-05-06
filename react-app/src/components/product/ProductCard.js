import React, { useState, useRef, useEffect, memo, useCallback } from "react";
import { Link } from "react-router-dom";
import { motion } from "framer-motion";
import { ShoppingCartIcon, StarIcon, HeartIcon as HeartSolidIcon } from "@heroicons/react/24/solid";
import { HeartIcon as HeartOutlineIcon } from "@heroicons/react/24/outline";
import { useCart } from "../../contexts/CartContext";
import { useAuth } from "../../contexts/AuthContext";
import { useWishlist } from "../../contexts/WishlistContext";
import toast from "react-hot-toast";
import { formatPrice, getDiscountPercent, getIconClass } from "../../utils/validators";

const ProductCard = memo(({ product, index = 0 }) => {
  // ✅ جميع Hooks أولاً
  const { addToCart } = useCart();
  const { isAuthenticated, user } = useAuth();
  const { isInWishlist, addToWishlist, removeFromWishlist } = useWishlist();
  const [featureIndex, setFeatureIndex] = useState(0);

  useEffect(() => {
    if (!product.features || product.features.length === 0) return;

    const interval = setInterval(() => {
      setFeatureIndex(prev => (prev + 1) % product.features.length);
    }, 2000);

    return () => clearInterval(interval);
  }, [product.features]);

  // States
  const [isHovered, setIsHovered] = useState(false);
  const [isFavoriting, setIsFavoriting] = useState(false);
  const [imageLoaded, setImageLoaded] = useState(false);
  const [imageError, setImageError] = useState(false);
  const isAddingRef = useRef(false);

  // ✅ تعريف isFavorite هنا (قبل useCallback)
  const isFavorite = product && product.id ? isInWishlist(product.id) : false;

  // ✅ useCallback الآن يمكنها استخدام isFavorite
  const toggleFavorite = useCallback(async (e) => {
    e.preventDefault();
    e.stopPropagation();
    
    if (!product || !product.id) return;
    if (isFavoriting) return;
    
    setIsFavoriting(true);
    
    try {
      if (isFavorite) {
        await removeFromWishlist(product.id);
        toast.success("Removed from wishlist");
      } else {
        await addToWishlist(product);
        toast.success("Added to wishlist");
      }
    } catch (error) {
      console.error("Error toggling favorite:", error);
      toast.error("Failed to update favorites");
    } finally {
      setTimeout(() => setIsFavoriting(false), 300);
    }
  }, [isFavorite, isFavoriting, product, addToWishlist, removeFromWishlist]);

  const handleAddToCart = useCallback((e) => {
    e.preventDefault();
    e.stopPropagation();
    
    // استخدام canBeOrdered بدلاً من stock check فقط
    if (!product || isAddingRef.current || !product.canBeOrdered) return;
    
    isAddingRef.current = true;
    
    addToCart({
      id: product.id,
      name: product.name,
      price: product.price,
      image: product.image,
      category: product.category,
      stock: product.stock,
      stockStatus: product.stockStatus,
      deliveryMessage: product.deliveryMessage
    });
    
    toast.success(`${product.name} added to cart!`);
    
    setTimeout(() => {
      isAddingRef.current = false;
    }, 800);
  }, [product, addToCart]);

  // ✅ التحقق من وجود product
  if (!product || !product.id) {
    return null;
  }

  // المتغيرات المحسوبة (بعد التأكد من وجود product)
  const hasDiscount = product.oldPrice && product.oldPrice > product.price;
  const discountPercent = hasDiscount ? getDiscountPercent(product.oldPrice, product.price) : 0;
  
  // استخدام الحقول الجديدة من الـ API
  const stockStatus = product.stockStatus;
  const deliveryMessage = product.deliveryMessage;
  const isInStock = product.isInStock;
  const isLowStock = product.isLowStock;
  const canBeOrdered = product.canBeOrdered;
  const isOutOfStock = !isInStock && stockStatus === 'OutOfStock';
  const isPreOrder = !isInStock && stockStatus === 'PreOrder';
  const isBackOrder = !isInStock && stockStatus === 'BackOrder';
  
  const isBestSeller = product.rating >= 4.8;
  const isNew = product.isNew || (product.createdAt && new Date(product.createdAt) > new Date(Date.now() - 30 * 24 * 60 * 60 * 1000));

  const fallbackImage = "https://via.placeholder.com/400x300?text=No+Image";
  const imageUrl = imageError ? fallbackImage : (product.image || fallbackImage);

  // دالة لعرض حالة المخزون بالألوان المناسبة
  const getStockStatusBadge = () => {
    if (isInStock && isLowStock) {
      return {
        text: "⚠️ Low Stock - Order soon",
        color: "bg-orange-500/90",
        icon: "⚠️"
      };
    }
    if (isInStock && !isLowStock) {
      return {
        text: "✅ In Stock",
        color: "bg-green-500/90",
        icon: "✅"
      };
    }
    if (isPreOrder) {
      return {
        text: "📦 Pre-Order Available",
        color: "bg-blue-500/90",
        icon: "📦"
      };
    }
    if (isBackOrder) {
      return {
        text: "🔄 Back Order Available",
        color: "bg-purple-500/90",
        icon: "🔄"
      };
    }
    if (isOutOfStock) {
      return {
        text: "❌ Out of Stock",
        color: "bg-red-500/90",
        icon: "❌"
      };
    }
    return null;
  };

  const renderStars = () => {
    const fullStars = Math.floor(product.rating || 0);
    const hasHalfStar = (product.rating || 0) % 1 >= 0.5;
    
    return (
      <div className="flex items-center">
        {[...Array(fullStars)].map((_, i) => (
          <StarIcon key={`full-${i}`} className="h-4 w-4 text-yellow-400" />
        ))}
        {hasHalfStar && (
          <StarIcon key="half" className="h-4 w-4 text-yellow-400" />
        )}
        {[...Array(5 - fullStars - (hasHalfStar ? 1 : 0))].map((_, i) => (
          <StarIcon key={`empty-${i}`} className="h-4 w-4 text-gray-600" />
        ))}
      </div>
    );
  };

  const stockBadge = getStockStatusBadge();

  return (
    <motion.div
      initial={{ opacity: 0, y: 30 }}
      whileInView={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.4, delay: Math.min(index * 0.05, 0.3) }}
      viewport={{ once: true, margin: "-50px" }}
      onMouseEnter={() => setIsHovered(true)}
      onMouseLeave={() => setIsHovered(false)}
      className="card group relative w-full bg-gray-800/50 backdrop-blur-sm rounded-xl overflow-hidden"
      whileHover={{ y: -5 }}
    >
      <button
        onClick={toggleFavorite}
        disabled={isFavoriting}
        className="absolute top-3 right-3 z-20 bg-gray-900/80 backdrop-blur-sm p-2 rounded-full transition-all duration-300 hover:scale-110 disabled:opacity-50"
        aria-label={isFavorite ? "Remove from favorites" : "Add to favorites"}
      >
        {isFavorite ? (
          <HeartSolidIcon className="h-5 w-5 text-red-500 animate-pulse" />
        ) : (
          <HeartOutlineIcon className="h-5 w-5 text-gray-300 hover:text-red-400 transition-colors" />
        )}
      </button>

      <Link to={`/product/${product.id}`} className="block">
        <div className="relative h-48 md:h-56 overflow-hidden bg-gray-700">
          {!imageLoaded && !imageError && (
            <div className="absolute inset-0 flex items-center justify-center">
              <div className="w-8 h-8 border-2 border-indigo-500 border-t-transparent rounded-full animate-spin" />
            </div>
          )}
          
          <motion.img
            src={imageUrl}
            alt={product.name}
            className={`w-full h-full object-cover transition-all duration-500 ${
              imageLoaded ? "opacity-100" : "opacity-0"
            } ${isHovered ? "scale-110" : "scale-100"}`}
            onLoad={() => setImageLoaded(true)}
            onError={() => {
              setImageError(true);
              setImageLoaded(true);
            }}
            loading="lazy"
          />
          
          <div className="absolute top-2 left-2 bg-indigo-600/90 backdrop-blur-sm text-white text-xs px-2 py-1 rounded-full font-medium">
            {product.category || "General"}
          </div>
          
          {/* عرض حالة المخزون في الزاوية */}
          {stockBadge && !isOutOfStock && (
            <div className={`absolute top-2 right-12 ${stockBadge.color} backdrop-blur-sm text-white text-xs px-2 py-1 rounded-full ${isLowStock ? 'animate-pulse' : ''}`}>
              {stockBadge.text}
            </div>
          )}
          
          {isOutOfStock && (
            <div className="absolute inset-0 bg-black/70 flex items-center justify-center z-10">
              <span className="bg-red-600 text-white px-3 py-1.5 rounded-full text-sm font-bold shadow-lg">
                {stockBadge?.text || "Out of Stock"}
              </span>
            </div>
          )}
          
          {/* إخفاء Best Seller و New إذا كان المنتج غير متوفر */}
          {isBestSeller && !isOutOfStock && (
            <div className="absolute bottom-2 left-2 bg-yellow-500/90 backdrop-blur-sm text-black text-xs px-2 py-1 rounded-full font-semibold">
              ⭐ Best Seller
            </div>
          )}
          
          {isNew && !isOutOfStock && (
            <div className="absolute bottom-2 left-2 bg-green-500/90 backdrop-blur-sm text-white text-xs px-2 py-1 rounded-full font-semibold">
              🔥 New
            </div>
          )}
          
          {hasDiscount && !isOutOfStock && (
            <div className="absolute bottom-2 right-2 bg-red-600/90 backdrop-blur-sm text-white text-xs px-2 py-1 rounded-full font-semibold">
              -{discountPercent}%
            </div>
          )}
          
          <div className={`absolute inset-0 bg-gradient-to-t from-gray-900 via-transparent to-transparent transition-opacity duration-300 ${
            isHovered ? "opacity-100" : "opacity-0"
          }`} />
        </div>

        <div className="p-4">
          <h3 className="font-semibold text-base md:text-lg mb-1 hover:text-indigo-400 transition-colors line-clamp-1">
            {product.name}
          </h3>

          <div className="flex items-center gap-2 mb-2">
            {renderStars()}
            <span className="text-xs text-gray-400">
              ({product.rating || 0})
            </span>
            {product.reviews > 0 && (
              <span className="text-xs text-green-500">
                {product.reviews} reviews
              </span>
            )}
          </div>

          {product.description && (
            <p className="text-sm text-gray-400 mb-3 line-clamp-2">
              {product.description}
            </p>
          )}

          {/* عرض رسالة التوصيل للمنتجات المتاحة */}
          {deliveryMessage && canBeOrdered && !isOutOfStock && (
            <div className="mb-3 text-xs text-gray-400 border-b border-gray-700 pb-2">
              <span className="font-medium">📦 Delivery:</span> {deliveryMessage}
            </div>
          )}

          <div className="flex items-center justify-between">
            <div>
              <div className="flex items-baseline gap-2 flex-wrap">
                <span className="text-xl md:text-2xl font-bold text-indigo-400">
                  {formatPrice(product.price)}
                </span>
                {hasDiscount && (
                  <span className="text-sm text-gray-500 line-through">
                    {formatPrice(product.oldPrice)}
                  </span>
                )}
              </div>

              {product.features?.length > 0 && !isOutOfStock && (
                <div className="text-xs text-green-400 mt-1 h-5 overflow-hidden relative">
                  <motion.div
                    key={featureIndex}
                    initial={{ y: 10, opacity: 0 }}
                    animate={{ y: 0, opacity: 1 }}
                    exit={{ y: -10, opacity: 0 }}
                    transition={{ duration: 0.4 }}
                    className="flex items-center gap-1"
                  >
                    <i className={`${getIconClass(product.features[featureIndex]?.icon)} text-green-400`} />
                    <span>
                      {product.features[featureIndex]?.name}
                      {product.features[featureIndex]?.value && (
                        <>: {product.features[featureIndex].value}</>
                      )}
                    </span>
                  </motion.div>
                </div>
              )}
              
              {/* عرض كمية المخزون المتبقية للمنتجات المنخفضة */}
              {isLowStock && isInStock && (
                <div className="text-xs text-orange-400 mt-1">
                  Only {product.stock} left in stock
                </div>
              )}
            </div>

            <button
              onClick={handleAddToCart}
              disabled={isAddingRef.current || !canBeOrdered}
              className={`bg-gradient-to-r from-indigo-600 to-purple-600 hover:from-indigo-500 hover:to-purple-500 text-white p-2.5 rounded-lg transition-all duration-300 shadow-lg hover:shadow-xl disabled:opacity-50 disabled:cursor-not-allowed disabled:hover:scale-100 hover:scale-110`}
              aria-label={canBeOrdered ? "Add to cart" : "Not available"}
            >
              {isAddingRef.current ? (
                <div className="w-5 h-5 border-2 border-white/30 border-t-white rounded-full animate-spin" />
              ) : (
                <ShoppingCartIcon className="h-5 w-5" />
              )}
            </button>
          </div>
          
          {/* رسالة إضافية للمنتجات التي تحتاج Pre-order أو Back-order */}
          {(isPreOrder || isBackOrder) && (
            <div className="mt-2 text-xs text-center text-blue-400 border-t border-gray-700 pt-2">
              {isPreOrder && "📦 Reserve now - Ships when available"}
              {isBackOrder && "🔄 Available for backorder"}
            </div>
          )}
        </div>
      </Link>
    </motion.div>
  );
});

ProductCard.displayName = "ProductCard";

export default ProductCard;