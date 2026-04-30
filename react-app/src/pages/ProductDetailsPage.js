import React, { useState, useRef } from "react";
import { useParams, useNavigate } from "react-router-dom";
import { motion } from "framer-motion";
import { useCart } from "../contexts/CartContext";
import { products } from "../data/products";
import {
  ShoppingCartIcon,
  StarIcon,
  CheckBadgeIcon,
} from "@heroicons/react/24/solid";

const ProductDetailsPage = () => {
  const { id } = useParams();
  const navigate = useNavigate();
  const { addToCart } = useCart();
  const [selectedQuantity, setSelectedQuantity] = useState(1);
  const [isAdding, setIsAdding] = useState(false);
  const product = products.find((p) => p.id === parseInt(id));

  if (!product) {
    return (
      <div className="max-w-7xl mx-auto px-4 py-16 text-center">
        <h2 className="text-2xl font-bold mb-4">Product Not Found</h2>
        <button onClick={() => navigate("/products")} className="btn-primary">
          Back to Products
        </button>
      </div>
    );
  }

  const handleAddToCart = () => {
    if (isAdding) return;
    
    setIsAdding(true);
    for (let i = 0; i < selectedQuantity; i++) {
      addToCart(product);
    }
    
    setTimeout(() => {
      setIsAdding(false);
    }, 1000);
  };

  const formatPrice = (price) => {
    return new Intl.NumberFormat("en-US", {
      style: "currency",
      currency: "USD",
    }).format(price);
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <div className="grid grid-cols-1 md:grid-cols-2 gap-8">
        <motion.div
          initial={{ opacity: 0, x: -30 }}
          animate={{ opacity: 1, x: 0 }}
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
            <span className="text-gray-500 ml-4">
              In Stock: {product.stock}
            </span>
          </div>

          <div className="text-4xl font-bold text-indigo-400 mb-4">
            {formatPrice(product.price)}
          </div>
          <p className="text-gray-300 mb-6 leading-relaxed">
            {product.description}
          </p>

          <div className="mb-6">
            <h3 className="font-semibold mb-2">Specifications:</h3>
            <ul className="space-y-1">
              {product.specs.map((spec, index) => (
                <li key={index} className="flex items-center text-gray-400">
                  <CheckBadgeIcon className="h-4 w-4 text-green-500 mr-2" />{" "}
                  {spec}
                </li>
              ))}
            </ul>
          </div>

          <div className="mb-6">
            <label className="block text-sm font-medium mb-2">Quantity:</label>
            <div className="flex items-center space-x-3">
              <button
                onClick={() =>
                  setSelectedQuantity(Math.max(1, selectedQuantity - 1))
                }
                className="bg-gray-700 hover:bg-gray-600 text-white w-10 h-10 rounded-lg"
              >
                -
              </button>
              <span className="text-xl font-semibold w-12 text-center">
                {selectedQuantity}
              </span>
              <button
                onClick={() =>
                  setSelectedQuantity(
                    Math.min(product.stock, selectedQuantity + 1),
                  )
                }
                className="bg-gray-700 hover:bg-gray-600 text-white w-10 h-10 rounded-lg"
              >
                +
              </button>
            </div>
          </div>

          <button
            onClick={handleAddToCart}
            disabled={isAdding}
            className="w-full btn-primary flex items-center justify-center gap-2 py-3 text-lg disabled:opacity-50 disabled:cursor-not-allowed"
          >
            <ShoppingCartIcon className="h-5 w-5" /> 
            {isAdding ? "Adding..." : "Add to Cart"}
          </button>
        </motion.div>
      </div>
    </div>
  );
};

export default ProductDetailsPage;