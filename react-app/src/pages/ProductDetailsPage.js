import React, { useState, useEffect } from "react";
import { useParams, useNavigate } from "react-router-dom";
import { motion } from "framer-motion";
import { useCart } from "../contexts/CartContext";
import { useWishlist } from "../contexts/WishlistContext";
import { getProductById } from "../api/productsApi";
import { ShoppingCartIcon, StarIcon, CheckBadgeIcon, ArrowLeftIcon, HeartIcon as HeartOutlineIcon } from "@heroicons/react/24/outline";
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
  const [isAdding, setIsAdding] = useState(false);
  const [isWishlistLoading, setIsWishlistLoading] = useState(false);

  useEffect(() => {
    const loadProduct = async () => {
      setLoading(true);
      try {
        const data = await getProductById(parseInt(id));
        setProduct(data);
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
    if (isAdding || product?.stock === 0) return;
    
    setIsAdding(true);
    for (let i = 0; i < selectedQuantity; i++) {
      addToCart(product);
    }
    toast.success(`${selectedQuantity} x ${product?.name} added to cart!`);
    setTimeout(() => {
      setIsAdding(false);
    }, 1000);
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

  const hasDiscount = product.oldPrice && product.oldPrice > product.price;
  const discountPercent = hasDiscount ? getDiscountPercent(product.oldPrice, product.price) : 0;
  const inWishlist = isInWishlist(product.id);

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 pb-24 md:pb-8">
      <button 
        onClick={() => navigate(-1)} 
        className="flex items-center gap-2 text-gray-400 hover:text-indigo-400 mb-6 transition-colors"
      >
        <ArrowLeftIcon className="h-5 w-5" /> Back
      </button>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-8">
        <motion.div
          initial={{ opacity: 0, x: -30 }}
          animate={{ opacity: 1, x: 0 }}
          transition={{ duration: 0.5 }}
        >
          <div className="bg-gray-800 rounded-xl overflow-hidden">
            <img
              src={product.image}
              alt={product.name}
              className="w-full h-96 object-cover"
            />
          </div>
        </motion.div>

        <motion.div
          initial={{ opacity: 0, x: 30 }}
          animate={{ opacity: 1, x: 0 }}
          transition={{ duration: 0.5 }}
        >
          <div className="mb-2">
            <span className="text-sm text-indigo-400">{product.category}</span>
            <h1 className="text-3xl font-bold mt-1">{product.name}</h1>
          </div>

          <div className="flex items-center mb-4">
            <div className="flex text-yellow-400">
              {[...Array(5)].map((_, i) => (
                <StarIcon
                  key={i}
                  className={`h-5 w-5 ${i < Math.floor(product.rating) ? "text-yellow-400" : "text-gray-600"}`}
                />
              ))}
            </div>
            <span className="text-gray-400 ml-2">({product.rating} / 5)</span>
            <span className={`ml-4 text-sm ${product.stock > 0 ? "text-green-400" : "text-red-400"}`}>
              {product.stock > 0 ? `In Stock: ${product.stock}` : "Out of Stock"}
            </span>
          </div>

          <div className="mb-4">
            <div className="flex items-baseline gap-3">
              <span className="text-4xl font-bold text-indigo-400">{formatPrice(product.price)}</span>
              {hasDiscount && (
                <>
                  <span className="text-lg text-gray-500 line-through">{formatPrice(product.oldPrice)}</span>
                  <span className="bg-green-600 text-white text-sm px-2 py-1 rounded-full">-{discountPercent}%</span>
                </>
              )}
            </div>
          </div>

          <p className="text-gray-300 mb-6 leading-relaxed">
            {product.description}
          </p>

          {product.specs && product.specs.length > 0 && (
            <div className="mb-6">
              <h3 className="font-semibold mb-2">Specifications:</h3>
              <ul className="space-y-1">
                {product.specs.map((spec, index) => (
                  <li key={index} className="flex items-center text-gray-400">
                    <CheckBadgeIcon className="h-4 w-4 text-green-500 mr-2" /> {spec}
                  </li>
                ))}
              </ul>
            </div>
          )}

          <div className="mb-6">
            <label className="block text-sm font-medium mb-2">Quantity:</label>
            <div className="flex items-center space-x-3">
              <button
                onClick={() => setSelectedQuantity(Math.max(1, selectedQuantity - 1))}
                disabled={product.stock === 0}
                className="bg-gray-700 hover:bg-gray-600 text-white w-10 h-10 rounded-lg transition-colors disabled:opacity-50"
              >
                -
              </button>
              <span className="text-xl font-semibold w-12 text-center">
                {selectedQuantity}
              </span>
              <button
                onClick={() => setSelectedQuantity(Math.min(product.stock, selectedQuantity + 1))}
                disabled={selectedQuantity >= product.stock || product.stock === 0}
                className="bg-gray-700 hover:bg-gray-600 text-white w-10 h-10 rounded-lg transition-colors disabled:opacity-50"
              >
                +
              </button>
            </div>
          </div>

          <div className="flex gap-4">
            <button
              onClick={handleAddToCart}
              disabled={isAdding || product.stock === 0}
              className="flex-1 btn-primary flex items-center justify-center gap-2 py-3 text-lg disabled:opacity-50 disabled:cursor-not-allowed"
            >
              <ShoppingCartIcon className="h-5 w-5" /> 
              {isAdding ? "Adding..." : product.stock === 0 ? "Out of Stock" : "Add to Cart"}
            </button>
            
            <button
              onClick={handleToggleWishlist}
              disabled={isWishlistLoading}
              className="bg-gray-700 hover:bg-gray-600 p-3 rounded-lg transition-colors disabled:opacity-50"
            >
              {inWishlist ? (
                <HeartSolidIcon className="h-6 w-6 text-red-500" />
              ) : (
                <HeartOutlineIcon className="h-6 w-6 text-gray-400 hover:text-red-500" />
              )}
            </button>
          </div>
        </motion.div>
      </div>
    </div>
  );
};

export default ProductDetailsPage;