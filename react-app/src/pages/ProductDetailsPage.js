import React, { useState, useEffect } from "react";
import { useParams, useNavigate } from "react-router-dom";
import { motion, AnimatePresence } from "framer-motion";
import { useCart } from "../contexts/CartContext";
import { useWishlist } from "../contexts/WishlistContext";
import { getProductById } from "../api/productsApi";
import { 
  ShoppingCartIcon, 
  StarIcon, 
  CheckBadgeIcon, 
  ArrowLeftIcon, 
  HeartIcon as HeartOutlineIcon,
  TruckIcon,
  ShieldCheckIcon,
  ArrowPathIcon,
  ClockIcon,
  ExclamationTriangleIcon,
  NoSymbolIcon,
  TagIcon,
  CubeIcon,
  ClipboardDocumentIcon
} from "@heroicons/react/24/outline";
import { HeartIcon as HeartSolidIcon } from "@heroicons/react/24/solid";
import LoadingSpinner from "../components/common/LoadingSpinner";
import { formatPrice, getDiscountPercent } from "../utils/validators";
import toast from "react-hot-toast";

const ProductDetailsPage = () => {
  const { id } = useParams();
  const navigate = useNavigate();
  const { addToCart } = useCart();
  const { isInWishlist, addToWishlist, removeFromWishlist } = useWishlist();
  const [product, setProduct] = useState(null);
  const [loading, setLoading] = useState(true);
  const [selectedQuantity, setSelectedQuantity] = useState(1);
  const [selectedImage, setSelectedImage] = useState(0);
  const [selectedVariant, setSelectedVariant] = useState(null);
  const [isAdding, setIsAdding] = useState(false);
  const [isWishlistLoading, setIsWishlistLoading] = useState(false);

  useEffect(() => {
    const loadProduct = async () => {
      setLoading(true);
      try {
        const data = await getProductById(parseInt(id));
        setProduct(data);
        // Reset selected variant if exists
        if (data.variants && data.variants.length > 0) {
          setSelectedVariant(data.variants[0]);
        }
      } catch (error) {
        console.error("Error loading product:", error);
        toast.error("Product not found");
        navigate("/products");
      } finally {
        setLoading(false);
      }
    };

    if (id) {
      loadProduct();
    }
  }, [id, navigate]);

  const handleAddToCart = () => {
    if (isAdding || !product.isInStock) return;
    
    setIsAdding(true);
    
    const currentPrice = selectedVariant 
      ? product.price + selectedVariant.priceAdjustment 
      : product.price;
    
    const cartItem = {
      id: product.id,
      name: product.name,
      price: currentPrice,
      image: product.primaryImageUrl || product.images?.[0]?.imageUrl,
      category: product.categoryName,
      stock: selectedVariant?.quantity || product.totalAvailableStock,
      sku: selectedVariant?.sku || product.sku,
      variant: selectedVariant?.variantName,
      quantity: selectedQuantity
    };
    
    // Add multiple quantities
    for (let i = 0; i < selectedQuantity; i++) {
      addToCart(cartItem);
    }
    
    toast.success(`${selectedQuantity} x ${product.name} added to cart!`);
    setTimeout(() => {
      setIsAdding(false);
    }, 1000);
  };

  const handleToggleWishlist = async () => {
    if (!product || isWishlistLoading) return;
    
    setIsWishlistLoading(true);
    if (isInWishlist(product.id)) {
      await removeFromWishlist(product.id);
      toast.success("Removed from wishlist");
    } else {
      await addToWishlist(product);
      toast.success("Added to wishlist");
    }
    setIsWishlistLoading(false);
  };

  const handleQuantityChange = (delta) => {
    const maxStock = selectedVariant 
      ? selectedVariant.quantity 
      : product.totalAvailableStock;
    setSelectedQuantity(prev => {
      const newValue = prev + delta;
      return Math.max(1, Math.min(maxStock, newValue));
    });
  };

  const getStockStatusInfo = () => {
    const isInStock = product.isInStock;
    const isLowStock = product.isLowStock;
    const stockStatus = product.stockStatus;
    
    if (isInStock && isLowStock) {
      return {
        icon: ExclamationTriangleIcon,
        text: `Low Stock - Only ${product.totalAvailableStock} left`,
        color: "text-orange-500",
        bgColor: "bg-orange-500/10"
      };
    }
    if (isInStock && !isLowStock) {
      return {
        icon: CheckBadgeIcon,
        text: `In Stock - ${product.totalAvailableStock} available`,
        color: "text-green-500",
        bgColor: "bg-green-500/10"
      };
    }
    if (product.allowPreOrder) {
      return {
        icon: ClockIcon,
        text: "Pre-Order Available",
        color: "text-blue-500",
        bgColor: "bg-blue-500/10"
      };
    }
    if (product.allowBackOrder) {
      return {
        icon: ArrowPathIcon,
        text: "Back Order Available",
        color: "text-purple-500",
        bgColor: "bg-purple-500/10"
      };
    }
    return {
      icon: NoSymbolIcon,
      text: "Out of Stock",
      color: "text-red-500",
      bgColor: "bg-red-500/10"
    };
  };

  const renderStars = () => {
    const fullStars = Math.floor(product.averageRating || 0);
    const hasHalfStar = (product.averageRating || 0) % 1 >= 0.5;
    
    return (
      <div className="flex items-center">
        {[...Array(fullStars)].map((_, i) => (
          <StarIcon key={`full-${i}`} className="h-5 w-5 text-yellow-400 fill-current" />
        ))}
        {hasHalfStar && (
          <StarIcon key="half" className="h-5 w-5 text-yellow-400 fill-current" />
        )}
        {[...Array(5 - fullStars - (hasHalfStar ? 1 : 0))].map((_, i) => (
          <StarIcon key={`empty-${i}`} className="h-5 w-5 text-gray-600" />
        ))}
      </div>
    );
  };

  const renderRatings = () => {
    if (!product.ratings || product.ratings.length === 0) return null;
    
    return (
      <div className="mt-4 pt-4 border-t border-gray-700">
        <h3 className="font-semibold mb-3">Customer Reviews ({product.ratingsCount})</h3>
        <div className="space-y-3">
          {product.ratings.slice(0, 3).map((rating) => (
            <div key={rating.id} className="bg-gray-800/50 rounded-lg p-3">
              <div className="flex items-center gap-2 mb-2">
                <div className="flex">
                  {[...Array(rating.stars)].map((_, i) => (
                    <StarIcon key={i} className="h-4 w-4 text-yellow-400 fill-current" />
                  ))}
                </div>
                <span className="text-sm font-medium">{rating.reviewerName}</span>
                <span className="text-xs text-gray-500">
                  {new Date(rating.createdAt).toLocaleDateString()}
                </span>
              </div>
              {rating.comment && (
                <p className="text-sm text-gray-300">{rating.comment}</p>
              )}
            </div>
          ))}
        </div>
      </div>
    );
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center min-h-[60vh]">
        <LoadingSpinner size="lg" />
      </div>
    );
  }

  if (!product) {
    return null;
  }

  const hasDiscount = product.hasActiveDiscount;
  const discountPercent = hasDiscount ? product.discountPercentage : 0;
  const inWishlist = isInWishlist(product.id);
  const stockInfo = getStockStatusInfo();
  const StockIcon = stockInfo.icon;
  
  const currentPrice = selectedVariant 
    ? product.price + selectedVariant.priceAdjustment 
    : product.price;
  
  const maxStock = selectedVariant 
    ? selectedVariant.quantity 
    : product.totalAvailableStock;
  const canBeOrdered = product.isInStock && product.isActive && maxStock > 0;

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 pb-24 md:pb-8">
      <button 
        onClick={() => navigate(-1)} 
        className="flex items-center gap-2 text-gray-400 hover:text-indigo-400 mb-6 transition-colors group"
      >
        <ArrowLeftIcon className="h-5 w-5 group-hover:-translate-x-1 transition-transform" /> 
        Back to Products
      </button>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-8 lg:gap-12">
        {/* Product Images Gallery */}
        <motion.div
          initial={{ opacity: 0, x: -30 }}
          animate={{ opacity: 1, x: 0 }}
          transition={{ duration: 0.5 }}
        >
          <div className="space-y-4">
            {/* Main Image */}
            <div className="bg-gray-800 rounded-xl overflow-hidden aspect-square">
              <img
                src={product.images?.[selectedImage]?.imageUrl || product.primaryImageUrl}
                alt={product.images?.[selectedImage]?.altText || product.name}
                className="w-full h-full object-cover transition-transform duration-300 hover:scale-105"
              />
            </div>
            
            {/* Thumbnails */}
            {product.images && product.images.length > 1 && (
              <div className="flex gap-2 overflow-x-auto pb-2">
                {product.images.map((img, index) => (
                  <button
                    key={img.id}
                    onClick={() => setSelectedImage(index)}
                    className={`w-20 h-20 rounded-lg overflow-hidden border-2 transition-all ${
                      selectedImage === index 
                        ? "border-indigo-500 ring-2 ring-indigo-500/20" 
                        : "border-gray-700 hover:border-gray-500"
                    }`}
                  >
                    <img
                      src={img.thumbnailUrl || img.imageUrl}
                      alt={img.altText || `${product.name} - ${index + 1}`}
                      className="w-full h-full object-cover"
                    />
                  </button>
                ))}
              </div>
            )}
          </div>
        </motion.div>

        {/* Product Info */}
        <motion.div
          initial={{ opacity: 0, x: 30 }}
          animate={{ opacity: 1, x: 0 }}
          transition={{ duration: 0.5 }}
        >
          {/* Category & Brand */}
          <div className="mb-2 flex items-center gap-2 flex-wrap">
            <span className="text-sm text-indigo-400 bg-indigo-500/10 px-2 py-1 rounded-full">
              {product.categoryName}
            </span>
            {product.brandName && product.brandName !== "No Brand" && (
              <span className="text-sm text-gray-400 bg-gray-700/50 px-2 py-1 rounded-full">
                {product.brandName}
              </span>
            )}
          </div>
          
          <h1 className="text-3xl lg:text-4xl font-bold mt-1 mb-3 gradient-text">
            {product.name}
          </h1>
          
          {/* SKU */}
          {product.sku && (
            <p className="text-sm text-gray-500 mb-3">
              SKU: {product.sku}
            </p>
          )}

          {/* Rating */}
          <div className="flex items-center gap-3 mb-4">
            {renderStars()}
            <span className="text-gray-400">({product.averageRating?.toFixed(1) || 0} / 5)</span>
            {product.ratingsCount > 0 && (
              <span className="text-sm text-green-500">
                {product.ratingsCount} reviews
              </span>
            )}
          </div>

          {/* Stock Status */}
          <div className={`${stockInfo.bgColor} rounded-lg p-3 mb-4 flex items-center gap-2`}>
            <StockIcon className={`h-5 w-5 ${stockInfo.color}`} />
            <span className={`font-medium ${stockInfo.color}`}>
              {stockInfo.text}
            </span>
          </div>

          {/* Delivery Message */}
          {product.deliveryMessage && canBeOrdered && (
            <div className="bg-blue-500/10 rounded-lg p-3 mb-4 flex items-center gap-2">
              <TruckIcon className="h-5 w-5 text-blue-500" />
              <span className="text-blue-400 text-sm">
                {product.deliveryMessage}
              </span>
            </div>
          )}

          {/* Price */}
          <div className="mb-6">
            <div className="flex items-baseline gap-3 flex-wrap">
              <span className="text-4xl lg:text-5xl font-bold text-indigo-400">
                {formatPrice(currentPrice)}
              </span>
              {hasDiscount && product.oldPrice && (
                <>
                  <span className="text-lg text-gray-500 line-through">
                    {formatPrice(product.oldPrice)}
                  </span>
                  <span className="bg-green-600 text-white text-sm px-2 py-1 rounded-full">
                    Save {discountPercent}%
                  </span>
                </>
              )}
            </div>
          </div>

          {/* Short Description */}
          {product.shortDescription && (
            <p className="text-gray-300 mb-6 leading-relaxed">
              {product.shortDescription}
            </p>
          )}

          {/* Variants */}
          {product.variants && product.variants.length > 0 && (
            <div className="mb-6">
              <h3 className="font-semibold mb-3 flex items-center gap-2">
                <CubeIcon className="h-5 w-5 text-gray-400" />
                Variants:
              </h3>
              <div className="grid grid-cols-2 gap-2">
                {product.variants.map((variant) => (
                  <button
                    key={variant.id}
                    onClick={() => {
                      setSelectedVariant(variant);
                      setSelectedQuantity(1);
                    }}
                    className={`p-3 rounded-lg border transition-all ${
                      selectedVariant?.id === variant.id
                        ? "border-indigo-500 bg-indigo-500/10"
                        : "border-gray-700 hover:border-gray-500"
                    }`}
                  >
                    <div className="font-medium">{variant.variantName}</div>
                    <div className="text-sm text-gray-400">
                      {formatPrice(product.price + variant.priceAdjustment)}
                    </div>
                    <div className="text-xs text-gray-500">
                      Stock: {variant.quantity}
                    </div>
                  </button>
                ))}
              </div>
            </div>
          )}

          {/* Features/Specifications */}
          {product.features && product.features.length > 0 && (
            <div className="mb-6">
              <h3 className="font-semibold mb-3 flex items-center gap-2">
                <ClipboardDocumentIcon className="h-5 w-5 text-gray-400" />
                Key Features:
              </h3>
              <div className="space-y-2">
                {product.features.map((feature, index) => (
                  <div key={index} className="flex items-start gap-2 text-gray-300">
                    {feature.icon && (
                      <i className={`${feature.icon} text-indigo-400 mt-0.5`} />
                    )}
                    <div>
                      <span className="font-medium">{feature.name}</span>
                      {feature.value && (
                        <span className="text-gray-400">: {feature.value}</span>
                      )}
                    </div>
                  </div>
                ))}
              </div>
            </div>
          )}

          {/* Tags */}
          {product.tags && product.tags.length > 0 && (
            <div className="mb-6">
              <h3 className="font-semibold mb-3 flex items-center gap-2">
                <TagIcon className="h-5 w-5 text-gray-400" />
                Tags:
              </h3>
              <div className="flex flex-wrap gap-2">
                {product.tags.map((tag, index) => (
                  <span key={index} className="text-xs bg-gray-700 px-3 py-1 rounded-full text-gray-300">
                    #{tag}
                  </span>
                ))}
              </div>
            </div>
          )}

          {/* Long Description */}
          {product.longDescription && (
            <div className="mb-6">
              <h3 className="font-semibold mb-3">Description:</h3>
              <div className="text-gray-300 leading-relaxed prose prose-invert max-w-none">
                {product.longDescription.split('\n').map((para, idx) => (
                  <p key={idx} className="mb-2">{para}</p>
                ))}
              </div>
            </div>
          )}

          {/* Ratings Section */}
          {renderRatings()}

          {/* Quantity Selector */}
          {canBeOrdered && (
            <div className="mb-6">
              <label className="block text-sm font-medium mb-2">Quantity:</label>
              <div className="flex items-center space-x-3">
                <button
                  onClick={() => handleQuantityChange(-1)}
                  disabled={selectedQuantity <= 1}
                  className="bg-gray-700 hover:bg-gray-600 text-white w-10 h-10 rounded-lg transition-colors disabled:opacity-50 disabled:cursor-not-allowed"
                >
                  -
                </button>
                <span className="text-xl font-semibold w-16 text-center">
                  {selectedQuantity}
                </span>
                <button
                  onClick={() => handleQuantityChange(1)}
                  disabled={selectedQuantity >= maxStock}
                  className="bg-gray-700 hover:bg-gray-600 text-white w-10 h-10 rounded-lg transition-colors disabled:opacity-50 disabled:cursor-not-allowed"
                >
                  +
                </button>
                <span className="text-sm text-gray-400">
                  {maxStock} available
                </span>
              </div>
            </div>
          )}

          {/* Action Buttons */}
          <div className="flex gap-4">
            <button
              onClick={handleAddToCart}
              disabled={isAdding || !canBeOrdered || !product.isPublished}
              className="flex-1 btn-primary flex items-center justify-center gap-2 py-3 text-lg disabled:opacity-50 disabled:cursor-not-allowed group"
            >
              <ShoppingCartIcon className="h-5 w-5 group-hover:scale-110 transition-transform" /> 
              {isAdding ? "Adding..." : !canBeOrdered ? "Out of Stock" : !product.isPublished ? "Coming Soon" : "Add to Cart"}
            </button>
            
            <button
              onClick={handleToggleWishlist}
              disabled={isWishlistLoading}
              className="bg-gray-700 hover:bg-gray-600 p-3 rounded-lg transition-all disabled:opacity-50 hover:scale-105"
            >
              {inWishlist ? (
                <HeartSolidIcon className="h-6 w-6 text-red-500 animate-pulse" />
              ) : (
                <HeartOutlineIcon className="h-6 w-6 text-gray-400 hover:text-red-500 transition-colors" />
              )}
            </button>
          </div>

          {/* Trust Badges */}
          <div className="mt-6 pt-6 border-t border-gray-700">
            <div className="grid grid-cols-3 gap-4 text-center">
              <div className="flex flex-col items-center gap-1">
                <TruckIcon className="h-6 w-6 text-indigo-400" />
                <span className="text-xs text-gray-400">Free Shipping</span>
              </div>
              <div className="flex flex-col items-center gap-1">
                <ShieldCheckIcon className="h-6 w-6 text-indigo-400" />
                <span className="text-xs text-gray-400">Secure Payment</span>
              </div>
              <div className="flex flex-col items-center gap-1">
                <ArrowPathIcon className="h-6 w-6 text-indigo-400" />
                <span className="text-xs text-gray-400">Easy Returns</span>
              </div>
            </div>
          </div>

          {/* SEO Meta Data Display (Hidden visually but available for SEO) */}
          <div className="hidden">
            <div itemProp="name">{product.name}</div>
            <div itemProp="description">{product.metaDescription || product.shortDescription}</div>
            <div itemProp="sku">{product.sku}</div>
            <div itemProp="brand" itemType="https://schema.org/Brand" itemProp="name">{product.brandName}</div>
            <div itemProp="category">{product.categoryName}</div>
          </div>
        </motion.div>
      </div>
    </div>
  );
};

export default ProductDetailsPage;