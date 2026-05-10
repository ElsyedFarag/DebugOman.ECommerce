import React, { useState, useEffect, useRef } from "react";
import { useParams, useNavigate, Link } from "react-router-dom";
import { motion, AnimatePresence } from "framer-motion";
import { useCart } from "../contexts/CartContext";
import { useWishlist } from "../contexts/WishlistContext";
import { getProductById } from "../api/productsApi";
import ProductSwiper from "../components/swipers/ProductSwiper";
import { 
  ShoppingCartIcon, StarIcon, CheckBadgeIcon, ArrowLeftIcon, 
  HeartIcon as HeartOutlineIcon, TruckIcon, ShieldCheckIcon,
  ArrowPathIcon, ClockIcon, ExclamationTriangleIcon, NoSymbolIcon,
  CubeIcon, ShareIcon, MagnifyingGlassIcon, XMarkIcon, 
  DocumentTextIcon, CpuChipIcon, BoltIcon
} from "@heroicons/react/24/outline";
import { HeartIcon as HeartSolidIcon } from "@heroicons/react/24/solid";
import LoadingSpinner from "../components/common/LoadingSpinner";
import { formatPrice } from "../utils/validators";
import toast from "react-hot-toast";

const ProductDetailsPage = () => {
  const { id } = useParams();
  const navigate = useNavigate();
  const { addToCart } = useCart();
  const { isInWishlist, addToWishlist, removeFromWishlist } = useWishlist();
  
  const [product, setProduct] = useState(null);
  const [relatedProducts, setRelatedProducts] = useState([]);
  const [loading, setLoading] = useState(true);
  const [selectedQuantity, setSelectedQuantity] = useState(1);
  const [selectedImage, setSelectedImage] = useState(0);
  const [selectedVariant, setSelectedVariant] = useState(null);
  const [isAdding, setIsAdding] = useState(false);
  const [isWishlistLoading, setIsWishlistLoading] = useState(false);
  const [activeTab, setActiveTab] = useState("description");
  const [isZoomOpen, setIsZoomOpen] = useState(false);
  const [zoomPosition, setZoomPosition] = useState(null);
  const [isSticky, setIsSticky] = useState(false);
  const [showShareMenu, setShowShareMenu] = useState(false);
  
  const imageContainerRef = useRef(null);
  const stickyTriggerRef = useRef(null);

  useEffect(() => {
    const loadProduct = async () => {
      setLoading(true);
      try {
        const data = await getProductById(parseInt(id));
        setProduct(data);
        if (data.variants && data.variants.length > 0) {
          setSelectedVariant(data.variants[0]);
        }
        setRelatedProducts([]);
      } catch (error) {
        console.error("Error loading product:", error);
        toast.error("Product not found");
        navigate("/products");
      } finally {
        setLoading(false);
      }
    };
    if (id) loadProduct();
  }, [id, navigate]);

  useEffect(() => {
    const handleScroll = () => {
      if (stickyTriggerRef.current) {
        setIsSticky(stickyTriggerRef.current.getBoundingClientRect().bottom <= 0);
      }
    };
    window.addEventListener("scroll", handleScroll);
    return () => window.removeEventListener("scroll", handleScroll);
  }, []);

  // دالة إضافة إلى السلة مع دعم Variant
  const handleAddToCart = () => {
    if (isAdding || !product?.isInStock) return;
    setIsAdding(true);
    
    // حساب السعر الصحيح للـ Variant
    const currentPrice = selectedVariant 
      ? product.price + selectedVariant.priceAdjustment 
      : product.price;
    
    // تحضير بيانات المنتج للسلة
    const cartItem = {
      id: product.id,
      productId: product.id,
      name: product.name,
      price: currentPrice,
      image: product.primaryImageUrl || product.images?.[0]?.imageUrl,
      category: product.categoryName,
      stock: selectedVariant?.quantity || product.totalAvailableStock,
      sku: selectedVariant?.sku || product.sku,
      variantId: selectedVariant?.id || null,
      variantName: selectedVariant?.variantName || null,
      variantSku: selectedVariant?.sku || null,
      quantity: selectedQuantity,
      hasDiscount: product.hasActiveDiscount,
      discountedPrice: product.getDiscountedPrice?.(),
      discountPercentage: product.discountPercentage
    };
    
    // إضافة المنتج إلى السلة مع معلومات الـ Variant
    addToCart(cartItem);
    
    const variantText = selectedVariant ? ` (${selectedVariant.variantName})` : '';
    toast.success(`${selectedQuantity} x ${product.name}${variantText} added to cart!`);
    setTimeout(() => setIsAdding(false), 1000);
  };

  const handleToggleWishlist = async () => {
    if (!product || isWishlistLoading) return;
    setIsWishlistLoading(true);
    if (isInWishlist(product.id)) {
      await removeFromWishlist(product.id);
    } else {
      await addToWishlist(product);
    }
    setIsWishlistLoading(false);
  };

  const handleQuantityChange = (delta) => {
    const maxStock = selectedVariant?.quantity || product?.totalAvailableStock || 1;
    setSelectedQuantity(prev => Math.max(1, Math.min(maxStock, prev + delta)));
  };

  const handleImageZoom = (e) => {
    if (!imageContainerRef.current) return;
    const { left, top, width, height } = imageContainerRef.current.getBoundingClientRect();
    const x = ((e.clientX - left) / width) * 100;
    const y = ((e.clientY - top) / height) * 100;
    setZoomPosition({ x: Math.min(Math.max(x, 0), 100), y: Math.min(Math.max(y, 0), 100) });
  };

  const copyShareLink = () => {
    navigator.clipboard.writeText(window.location.href);
    toast.success("Link copied to clipboard!");
    setShowShareMenu(false);
  };

  const getStockStatusInfo = () => {
    if (!product) return { icon: NoSymbolIcon, text: "Unavailable", color: "text-red-500", bgColor: "bg-red-500/10" };
    if (product.isInStock && product.isLowStock) {
      const stock = selectedVariant?.quantity || product.totalAvailableStock;
      return { icon: ExclamationTriangleIcon, text: `Only ${stock} left`, color: "text-orange-500", bgColor: "bg-orange-500/10" };
    }
    if (product.isInStock && !product.isLowStock) {
      return { icon: CheckBadgeIcon, text: "In Stock", color: "text-green-500", bgColor: "bg-green-500/10" };
    }
    if (product.allowPreOrder) {
      return { icon: ClockIcon, text: "Pre-Order Available", color: "text-blue-500", bgColor: "bg-blue-500/10" };
    }
    return { icon: NoSymbolIcon, text: "Out of Stock", color: "text-red-500", bgColor: "bg-red-500/10" };
  };

  const renderStars = (rating, size = "h-5 w-5") => {
    const fullStars = Math.floor(rating || 0);
    const hasHalfStar = (rating || 0) % 1 >= 0.5;
    return (
      <div className="flex items-center">
        {[...Array(fullStars)].map((_, i) => (
          <StarIcon key={i} className={`${size} text-yellow-400 fill-current`} />
        ))}
        {hasHalfStar && <StarIcon className={`${size} text-yellow-400 fill-current`} />}
        {[...Array(5 - fullStars - (hasHalfStar ? 1 : 0))].map((_, i) => (
          <StarIcon key={i} className={`${size} text-gray-600`} />
        ))}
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

  if (!product) return null;

  const hasDiscount = product.hasActiveDiscount;
  const discountPercent = product.discountPercentage;
  const inWishlist = isInWishlist(product.id);
  const stockInfo = getStockStatusInfo();
  const StockIcon = stockInfo.icon;
  const currentPrice = selectedVariant 
    ? product.price + selectedVariant.priceAdjustment 
    : product.price;
  const maxStock = selectedVariant?.quantity || product.totalAvailableStock;
  const canBeOrdered = product.isInStock && product.isActive && maxStock > 0;

  return (
    <div className="bg-gray-900 min-h-screen">
      {/* Breadcrumb Navigation */}
      <div className="bg-gray-800/50 border-b border-gray-700 sticky top-0 z-40 backdrop-blur-md">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-3">
          <div className="flex items-center gap-4 text-sm">
            <button 
              onClick={() => navigate(-1)} 
              className="flex items-center gap-2 text-gray-400 hover:text-indigo-400 transition-colors"
            >
              <ArrowLeftIcon className="h-4 w-4" /> Back
            </button>
            <div className="h-4 w-px bg-gray-700" />
            <Link to="/" className="text-gray-400 hover:text-indigo-400">Home</Link>
            <span className="text-gray-600">/</span>
            <Link to="/products" className="text-gray-400 hover:text-indigo-400">Products</Link>
            <span className="text-gray-600">/</span>
            <span className="text-gray-300 truncate">{product.name}</span>
          </div>
        </div>
      </div>

      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-8 lg:gap-12">
          {/* Left Column - Image Gallery */}
          <div>
            <div className="relative">
              <div 
                ref={imageContainerRef} 
                className="relative bg-gray-800 rounded-2xl overflow-hidden aspect-square cursor-crosshair group" 
                onMouseMove={handleImageZoom} 
                onMouseLeave={() => setZoomPosition(null)}
              >
                <img 
                  src={product.images?.[selectedImage]?.imageUrl || product.primaryImageUrl} 
                  alt={product.images?.[selectedImage]?.altText || product.name} 
                  className="w-full h-full object-cover" 
                />
                <button 
                  onClick={() => setIsZoomOpen(true)} 
                  className="absolute bottom-4 right-4 p-2 bg-black/50 rounded-full backdrop-blur-sm opacity-0 group-hover:opacity-100 transition-opacity"
                >
                  <MagnifyingGlassIcon className="h-5 w-5 text-white" />
                </button>
              </div>
              {zoomPosition && (
                <div 
                  className="hidden lg:block absolute inset-0 pointer-events-none overflow-hidden rounded-2xl" 
                  style={{ 
                    backgroundImage: `url(${product.images?.[selectedImage]?.imageUrl || product.primaryImageUrl})`, 
                    backgroundPosition: `${zoomPosition.x}% ${zoomPosition.y}%`, 
                    backgroundSize: "200%" 
                  }} 
                />
              )}
            </div>
            {product.images && product.images.length > 1 && (
              <div className="flex gap-3 mt-4 overflow-x-auto pb-2 scrollbar-thin">
                {product.images.map((img, index) => (
                  <button 
                    key={img.id} 
                    onClick={() => setSelectedImage(index)} 
                    className={`relative flex-shrink-0 w-20 h-20 rounded-xl overflow-hidden border-2 transition-all ${
                      selectedImage === index 
                        ? "border-indigo-500 ring-2 ring-indigo-500/20 shadow-lg" 
                        : "border-gray-700 hover:border-gray-500"
                    }`}
                  >
                    <img src={img.thumbnailUrl || img.imageUrl} alt={img.altText} className="w-full h-full object-cover" />
                  </button>
                ))}
              </div>
            )}
          </div>

          {/* Right Column - Product Info */}
          <div>
            <div ref={stickyTriggerRef}>
              <div className="space-y-6">
                <div className="flex items-center gap-2 flex-wrap">
                  <Link 
                    to={`/products?category=${product.categoryName}`} 
                    className="text-sm text-indigo-400 bg-indigo-500/10 px-3 py-1 rounded-full hover:bg-indigo-500/20 transition"
                  >
                    {product.categoryName}
                  </Link>
                  {product.brandName && product.brandName !== "No Brand" && (
                    <span className="text-sm text-gray-400 bg-gray-700/50 px-3 py-1 rounded-full">
                      {product.brandName}
                    </span>
                  )}
                </div>
                
                <h1 className="text-2xl lg:text-3xl font-bold text-white leading-tight">{product.name}</h1>
                
                {product.sku && <p className="text-sm text-gray-500">SKU: {product.sku}</p>}
                
                <div className="flex items-center gap-3">
                  {renderStars(product.averageRating)}
                  <span className="text-gray-400">({product.averageRating?.toFixed(1) || 0})</span>
                  <Link to="#reviews" className="text-sm text-indigo-400 hover:underline">
                    {product.ratingsCount} reviews
                  </Link>
                </div>
                
                <div className="flex items-baseline gap-3 flex-wrap">
                  <span className="text-4xl font-bold text-indigo-400">{formatPrice(currentPrice)}</span>
                  {hasDiscount && product.oldPrice && (
                    <>
                      <span className="text-lg text-gray-500 line-through">{formatPrice(product.oldPrice)}</span>
                      <span className="bg-green-600 text-white text-sm px-2 py-1 rounded-full">
                        Save {discountPercent}%
                      </span>
                    </>
                  )}
                </div>
                
                <div className={`${stockInfo.bgColor} rounded-xl p-3 flex items-center gap-2`}>
                  <StockIcon className={`h-5 w-5 ${stockInfo.color}`} />
                  <span className={`font-medium ${stockInfo.color}`}>{stockInfo.text}</span>
                </div>
                
                {product.shortDescription && (
                  <p className="text-gray-300 leading-relaxed">{product.shortDescription}</p>
                )}
                
                {/* Variants Selection */}
                {product.variants && product.variants.length > 0 && (
                  <div>
                    <h3 className="font-semibold text-white mb-3 flex items-center gap-2">
                      <CubeIcon className="h-5 w-5 text-gray-400" />
                      Select Variant:
                    </h3>
                    <div className="grid grid-cols-2 gap-3">
                      {product.variants.map((variant) => (
                        <button
                          key={variant.id}
                          onClick={() => {
                            setSelectedVariant(variant);
                            setSelectedQuantity(1);
                          }}
                          className={`p-4 rounded-xl border-2 transition-all text-left ${
                            selectedVariant?.id === variant.id
                              ? "border-indigo-500 bg-indigo-500/10 ring-2 ring-indigo-500/20"
                              : "border-gray-700 hover:border-gray-500 bg-gray-800/50"
                          }`}
                        >
                          <div className="font-medium text-white">{variant.variantName}</div>
                          <div className="text-sm text-indigo-400 mt-1">
                            {formatPrice(product.price + variant.priceAdjustment)}
                          </div>
                          <div className="text-xs text-gray-500 mt-1">Stock: {variant.quantity}</div>
                        </button>
                      ))}
                    </div>
                  </div>
                )}
                
                {/* Quantity Selector */}
                {canBeOrdered && (
                  <div>
                    <label className="block text-sm font-medium text-white mb-3">Quantity:</label>
                    <div className="flex items-center gap-4">
                      <div className="flex items-center bg-gray-800 rounded-xl border border-gray-700">
                        <button 
                          onClick={() => handleQuantityChange(-1)} 
                          disabled={selectedQuantity <= 1} 
                          className="px-4 py-3 text-white hover:bg-gray-700 disabled:opacity-50 transition rounded-l-xl"
                        >
                          -
                        </button>
                        <span className="w-16 text-center text-white font-semibold text-lg">{selectedQuantity}</span>
                        <button 
                          onClick={() => handleQuantityChange(1)} 
                          disabled={selectedQuantity >= maxStock} 
                          className="px-4 py-3 text-white hover:bg-gray-700 disabled:opacity-50 transition rounded-r-xl"
                        >
                          +
                        </button>
                      </div>
                      <span className="text-sm text-gray-400">{maxStock} items available</span>
                    </div>
                  </div>
                )}
                
                {/* Action Buttons */}
                <div className="flex gap-4 pt-4">
                  <button 
                    onClick={handleAddToCart} 
                    disabled={isAdding || !canBeOrdered || !product.isPublished} 
                    className="flex-1 bg-gradient-to-r from-indigo-600 to-purple-600 hover:from-indigo-500 hover:to-purple-500 text-white font-semibold py-4 px-6 rounded-xl transition-all disabled:opacity-50 disabled:cursor-not-allowed flex items-center justify-center gap-2 text-lg shadow-lg"
                  >
                    <ShoppingCartIcon className="h-5 w-5" />
                    {isAdding ? "Adding..." : !canBeOrdered ? "Out of Stock" : !product.isPublished ? "Coming Soon" : "Add to Cart"}
                  </button>
                  
                  <button 
                    onClick={handleToggleWishlist} 
                    disabled={isWishlistLoading} 
                    className="bg-gray-800 hover:bg-gray-700 p-4 rounded-xl transition-all disabled:opacity-50 border border-gray-700"
                  >
                    {inWishlist ? (
                      <HeartSolidIcon className="h-6 w-6 text-red-500" />
                    ) : (
                      <HeartOutlineIcon className="h-6 w-6 text-gray-400 hover:text-red-500 transition" />
                    )}
                  </button>
                  
                  <div className="relative">
                    <button 
                      onClick={() => setShowShareMenu(!showShareMenu)} 
                      className="bg-gray-800 hover:bg-gray-700 p-4 rounded-xl transition-all border border-gray-700"
                    >
                      <ShareIcon className="h-6 w-6 text-gray-400" />
                    </button>
                    {showShareMenu && (
                      <div className="absolute right-0 mt-2 w-48 bg-gray-800 rounded-xl shadow-xl border border-gray-700 z-10">
                        <button onClick={copyShareLink} className="w-full text-left px-4 py-2 text-gray-300 hover:bg-gray-700 rounded-xl transition">
                          Copy Link
                        </button>
                      </div>
                    )}
                  </div>
                </div>
                
                {/* Shipping Info */}
                <div className="grid grid-cols-3 gap-3 pt-4">
                  <div className="bg-gray-800/50 rounded-xl p-3 text-center">
                    <TruckIcon className="h-6 w-6 text-indigo-400 mx-auto mb-2" />
                    <p className="text-xs text-gray-400">Free Shipping</p>
                  </div>
                  <div className="bg-gray-800/50 rounded-xl p-3 text-center">
                    <ShieldCheckIcon className="h-6 w-6 text-indigo-400 mx-auto mb-2" />
                    <p className="text-xs text-gray-400">2 Year Warranty</p>
                  </div>
                  <div className="bg-gray-800/50 rounded-xl p-3 text-center">
                    <ArrowPathIcon className="h-6 w-6 text-indigo-400 mx-auto mb-2" />
                    <p className="text-xs text-gray-400">30 Days Return</p>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>

        {/* Product Tabs */}
        <div className="mt-16">
          <div className="border-b border-gray-700">
            <div className="flex gap-6 overflow-x-auto">
              <button 
                onClick={() => setActiveTab("description")} 
                className={`pb-3 px-1 font-medium transition-all relative ${
                  activeTab === "description" 
                    ? "text-indigo-400 border-b-2 border-indigo-400" 
                    : "text-gray-400 hover:text-gray-300"
                }`}
              >
                <DocumentTextIcon className="h-5 w-5 inline mr-2" />Product Details
              </button>
              <button 
                onClick={() => setActiveTab("specifications")} 
                className={`pb-3 px-1 font-medium transition-all relative ${
                  activeTab === "specifications" 
                    ? "text-indigo-400 border-b-2 border-indigo-400" 
                    : "text-gray-400 hover:text-gray-300"
                }`}
              >
                <CpuChipIcon className="h-5 w-5 inline mr-2" />Specifications
              </button>
              <button 
                onClick={() => setActiveTab("reviews")} 
                className={`pb-3 px-1 font-medium transition-all relative ${
                  activeTab === "reviews" 
                    ? "text-indigo-400 border-b-2 border-indigo-400" 
                    : "text-gray-400 hover:text-gray-300"
                }`}
              >
                <StarIcon className="h-5 w-5 inline mr-2" />Reviews ({product.ratingsCount || 0})
              </button>
            </div>
          </div>
          
          <div className="py-8">
            <AnimatePresence mode="wait">
              {activeTab === "description" && (
                <motion.div 
                  key="description" 
                  initial={{ opacity: 0, y: 10 }} 
                  animate={{ opacity: 1, y: 0 }} 
                  exit={{ opacity: 0, y: -10 }} 
                  className="prose prose-invert max-w-none"
                >
                  {product.longDescription ? (
                    <div className="text-gray-300 leading-relaxed space-y-4 whitespace-pre-line">
                      {product.longDescription}
                    </div>
                  ) : (
                    <p className="text-gray-400">No description available.</p>
                  )}
                </motion.div>
              )}
              
              {activeTab === "specifications" && (
                <motion.div 
                  key="specifications" 
                  initial={{ opacity: 0, y: 10 }} 
                  animate={{ opacity: 1, y: 0 }} 
                  exit={{ opacity: 0, y: -10 }}
                >
                  <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                    {product.features && product.features.map((feature, idx) => (
                      <div key={idx} className="flex items-start gap-3 p-4 bg-gray-800/30 rounded-xl hover:bg-gray-800/50 transition-all">
                        <BoltIcon className="h-5 w-5 text-indigo-400 mt-0.5" />
                        <div>
                          <span className="font-medium text-white">{feature.name}</span>
                          {feature.value && <p className="text-gray-400 text-sm mt-1">{feature.value}</p>}
                        </div>
                      </div>
                    ))}
                    {(!product.features || product.features.length === 0) && (
                      <p className="text-gray-400">No specifications available.</p>
                    )}
                  </div>
                </motion.div>
              )}
              
              {activeTab === "reviews" && (
                <motion.div 
                  key="reviews" 
                  initial={{ opacity: 0, y: 10 }} 
                  animate={{ opacity: 1, y: 0 }} 
                  exit={{ opacity: 0, y: -10 }}
                >
                  {product.ratings && product.ratings.length > 0 ? (
                    <div className="space-y-6">
                      {product.ratings.map((rating) => (
                        <div key={rating.id} className="bg-gray-800/30 rounded-xl p-5">
                          <div className="flex items-center justify-between mb-3 flex-wrap gap-2">
                            <div className="flex items-center gap-3">
                              {renderStars(rating.stars, "h-4 w-4")}
                              <span className="font-medium text-white">{rating.reviewerName}</span>
                            </div>
                            <span className="text-sm text-gray-500">
                              {new Date(rating.createdAt).toLocaleDateString()}
                            </span>
                          </div>
                          {rating.comment && <p className="text-gray-300">{rating.comment}</p>}
                        </div>
                      ))}
                    </div>
                  ) : (
                    <div className="text-center py-12">
                      <StarIcon className="h-16 w-16 text-gray-600 mx-auto mb-4" />
                      <p className="text-gray-400">No reviews yet. Be the first to review this product!</p>
                    </div>
                  )}
                </motion.div>
              )}
            </AnimatePresence>
          </div>
        </div>
      </div>

      {/* Sticky Mobile Bottom Bar */}
      {canBeOrdered && (
        <div className="lg:hidden fixed bottom-0 left-0 right-0 bg-gray-900 border-t border-gray-700 p-4 z-50">
          <div className="flex gap-3">
            <div className="flex-1">
              <div className="text-sm text-gray-400">Total Price</div>
              <div className="text-xl font-bold text-indigo-400">
                {formatPrice(currentPrice * selectedQuantity)}
              </div>
            </div>
            <button 
              onClick={handleAddToCart} 
              disabled={isAdding} 
              className="flex-1 bg-indigo-600 text-white py-3 rounded-xl font-semibold flex items-center justify-center gap-2"
            >
              <ShoppingCartIcon className="h-5 w-5" />Add to Cart
            </button>
          </div>
        </div>
      )}

      {/* Fullscreen Zoom Modal */}
      {isZoomOpen && (
        <div 
          className="fixed inset-0 z-50 bg-black/95 flex items-center justify-center p-4" 
          onClick={() => setIsZoomOpen(false)}
        >
          <button 
            className="absolute top-4 right-4 p-2 bg-white/10 rounded-full hover:bg-white/20 transition" 
            onClick={() => setIsZoomOpen(false)}
          >
            <XMarkIcon className="h-6 w-6 text-white" />
          </button>
          <img 
            src={product.images?.[selectedImage]?.imageUrl || product.primaryImageUrl} 
            alt={product.name} 
            className="max-w-full max-h-full object-contain" 
            onClick={(e) => e.stopPropagation()} 
          />
        </div>
      )}

      {/* Sticky Sidebar for Desktop */}
      {isSticky && canBeOrdered && (
        <motion.div 
          initial={{ y: -100, opacity: 0 }} 
          animate={{ y: 0, opacity: 1 }} 
          className="hidden lg:block fixed top-0 right-0 left-0 bg-gray-900/95 backdrop-blur-md border-b border-gray-700 z-40 shadow-lg"
        >
          <div className="max-w-7xl mx-auto px-8 py-3">
            <div className="flex items-center justify-between">
              <div className="flex items-center gap-4">
                <img src={product.primaryImageUrl} alt={product.name} className="w-12 h-12 rounded-lg object-cover" />
                <div>
                  <h3 className="font-semibold text-white">{product.name}</h3>
                  <div className="text-indigo-400 font-bold">{formatPrice(currentPrice)}</div>
                </div>
              </div>
              <div className="flex items-center gap-4">
                <div className="flex items-center gap-2">
                  <button 
                    onClick={() => handleQuantityChange(-1)} 
                    className="bg-gray-800 px-3 py-1 rounded-lg hover:bg-gray-700 transition"
                  >
                    -
                  </button>
                  <span className="w-12 text-center font-semibold">{selectedQuantity}</span>
                  <button 
                    onClick={() => handleQuantityChange(1)} 
                    className="bg-gray-800 px-3 py-1 rounded-lg hover:bg-gray-700 transition"
                  >
                    +
                  </button>
                </div>
                <button 
                  onClick={handleAddToCart} 
                  className="bg-indigo-600 hover:bg-indigo-500 text-white px-6 py-2 rounded-xl font-semibold flex items-center gap-2"
                >
                  <ShoppingCartIcon className="h-5 w-5" /> Add to Cart
                </button>
              </div>
            </div>
          </div>
        </motion.div>
      )}
    </div>
  );
};

export default ProductDetailsPage;