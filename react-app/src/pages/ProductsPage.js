import React, { useState, useEffect } from "react";
import { useSearchParams } from "react-router-dom";
import { motion, AnimatePresence } from "framer-motion";
import { useDebounce } from "../hooks/useDebounce";
import LoadingSpinner from "../components/common/LoadingSpinner";
import { getAllProducts } from "../api/productsApi";
import {
  MagnifyingGlassIcon,
  FunnelIcon,
} from "@heroicons/react/24/outline";
import ProductCard from "../components/product/ProductCard";

const ProductsPage = () => {
  const [searchParams, setSearchParams] = useSearchParams();
  const [products, setProducts] = useState([]);
  const [loading, setLoading] = useState(true);
  const [searchTerm, setSearchTerm] = useState(
    searchParams.get("search") || "",
  );
  const [selectedCategory, setSelectedCategory] = useState(
    searchParams.get("category") || "All",
  );
  const [priceRange, setPriceRange] = useState({ min: 0, max: 500 });
  const [isFilterOpen, setIsFilterOpen] = useState(false);

  const categories = [
    "All",
    "IoT Devices",
    "Robotics Kits",
    "Sensors",
    "Microcontrollers",
    "Transistors",
    "Accessories",
  ];

  const debouncedSearch = useDebounce(searchTerm, 300);

  useEffect(() => {
    const loadProducts = async () => {
      setLoading(true);
      try {
        const data = await getAllProducts();
        setProducts(Array.isArray(data) ? data : []);
      } catch (error) {
        console.error("Error loading products:", error);
        setProducts([]);
      } finally {
        setLoading(false);
      }
    };

    loadProducts();
  }, []);

  const filteredProducts = products.filter((product) => {
    const matchesSearch =
      debouncedSearch === "" ||
      product.name?.toLowerCase().includes(debouncedSearch.toLowerCase()) ||
      product.description
        ?.toLowerCase()
        .includes(debouncedSearch.toLowerCase());
    const matchesCategory =
      selectedCategory === "All" || product.category === selectedCategory;
    const matchesPrice =
      product.price >= priceRange.min && product.price <= priceRange.max;
    return matchesSearch && matchesCategory && matchesPrice;
  });

  const handleCategoryChange = (category) => {
    setSelectedCategory(category);
    const newParams = new URLSearchParams(searchParams);
    if (category !== "All") newParams.set("category", category);
    else newParams.delete("category");
    setSearchParams(newParams);
    setIsFilterOpen(false);
  };

  const handleSearchSubmit = (e) => {
    e.preventDefault();
    const newParams = new URLSearchParams(searchParams);
    if (searchTerm.trim()) newParams.set("search", searchTerm.trim());
    else newParams.delete("search");
    setSearchParams(newParams);
  };

  const clearFilters = () => {
    setSearchTerm("");
    setSelectedCategory("All");
    setPriceRange({ min: 0, max: 500 });
    setSearchParams({});
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 pb-24 md:pb-8">
      <div className="mb-8">
        <h1 className="text-3xl font-bold gradient-text mb-2">Products</h1>
        <p className="text-gray-400">
          Discover our collection of IoT devices and robotics components
        </p>
      </div>

      <div className="flex flex-col md:flex-row gap-4 mb-8">
        <form onSubmit={handleSearchSubmit} className="flex-1 relative">
          <MagnifyingGlassIcon className="absolute left-3 top-1/2 transform -translate-y-1/2 h-5 w-5 text-gray-400" />
          <input
            type="text"
            placeholder="Search products..."
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            className="w-full pl-10 pr-4 py-3 bg-gray-800 border border-gray-700 rounded-lg focus:outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20 transition-all"
          />
        </form>
        <button
          onClick={() => setIsFilterOpen(!isFilterOpen)}
          className="md:hidden flex items-center justify-center gap-2 bg-gray-800 px-4 py-3 rounded-lg hover:bg-gray-700 transition-colors"
        >
          <FunnelIcon className="h-5 w-5" /> Filters
        </button>
      </div>

      <div className="flex flex-col md:flex-row gap-8">
        <div
          className={`${isFilterOpen ? "block" : "hidden"} md:block w-full md:w-72 space-y-6`}
        >
          <div className="bg-gray-800/50 backdrop-blur-sm rounded-xl p-5 sticky top-24">
            <div className="flex justify-between items-center mb-4">
              <h3 className="font-semibold text-lg">Filters</h3>
              <button
                onClick={clearFilters}
                className="text-sm text-indigo-400 hover:text-indigo-300 transition-colors"
              >
                Clear all
              </button>
            </div>

            <div className="space-y-6">
              <div>
                <h4 className="font-medium mb-3 text-gray-300">Categories</h4>
                <div className="space-y-2 max-h-64 overflow-y-auto">
                  {categories.map((category) => (
                    <label
                      key={category}
                      className="flex items-center space-x-3 cursor-pointer group"
                    >
                      <input
                        type="radio"
                        name="category"
                        checked={selectedCategory === category}
                        onChange={() => handleCategoryChange(category)}
                        className="w-4 h-4 text-indigo-500 focus:ring-indigo-500 focus:ring-offset-0"
                      />
                      <span className="text-gray-300 group-hover:text-indigo-400 transition-colors">
                        {category}
                      </span>
                    </label>
                  ))}
                </div>
              </div>

              <div>
                <h4 className="font-medium mb-3 text-gray-300">Price Range</h4>
                <div className="space-y-3">
                  <input
                    type="range"
                    min="0"
                    max="500"
                    value={priceRange.max}
                    onChange={(e) =>
                      setPriceRange({
                        ...priceRange,
                        max: parseInt(e.target.value),
                      })
                    }
                    className="w-full h-2 bg-gray-700 rounded-lg accent-indigo-500"
                  />
                  <div className="flex justify-between text-sm text-gray-400">
                    <span>${priceRange.min}</span>
                    <span>${priceRange.max}</span>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>

        <div className="flex-1">
          {loading ? (
            <div className="flex justify-center py-12">
              <LoadingSpinner size="lg" />
            </div>
          ) : filteredProducts.length === 0 ? (
            <motion.div
              initial={{ opacity: 0 }}
              animate={{ opacity: 1 }}
              className="text-center py-16 bg-gray-800/30 rounded-xl"
            >
              <p className="text-gray-400 text-lg">No products found.</p>
              <button
                onClick={clearFilters}
                className="mt-4 text-indigo-400 hover:text-indigo-300 transition-colors"
              >
                Clear all filters
              </button>
            </motion.div>
          ) : (
            <>
              <p className="text-gray-400 mb-4">
                Found {filteredProducts.length} products
              </p>
              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6">
                <AnimatePresence mode="wait">
                  {filteredProducts.map((product, index) => (
                    <ProductCard
                      key={product.id}
                      product={product}
                      index={index}
                    />
                  ))}
                </AnimatePresence>
              </div>
            </>
          )}
        </div>
      </div>
    </div>
  );
};

export default ProductsPage;