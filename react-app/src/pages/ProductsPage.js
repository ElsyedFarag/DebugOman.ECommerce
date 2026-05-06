import React, { useState, useEffect, useCallback } from "react";
import { useSearchParams } from "react-router-dom";
import { motion, AnimatePresence } from "framer-motion";
import { useDebounce } from "../hooks/useDebounce";
import LoadingSpinner from "../components/common/LoadingSpinner";
import { getFilteredProducts } from "../api/productsApi";
import { getCategories } from "../api/categoriesApi";
import {
  MagnifyingGlassIcon,
  FunnelIcon,
  XMarkIcon,
  ChevronLeftIcon,
  ChevronRightIcon,
  CheckCircleIcon,
  ExclamationTriangleIcon,
  ClockIcon,
  ArrowPathIcon,
  NoSymbolIcon,  // ✅ استبدال BanIcon بـ NoSymbolIcon
} from "@heroicons/react/24/outline";
import ProductCard from "../components/product/ProductCard";

const ProductsPage = () => {
  const [searchParams, setSearchParams] = useSearchParams();
  
  // State
  const [products, setProducts] = useState([]);
  const [categories, setCategories] = useState(["All"]);
  const [loading, setLoading] = useState(true);
  const [totalPages, setTotalPages] = useState(0);
  const [totalCount, setTotalCount] = useState(0);
  
  // Filter states
  const [searchTerm, setSearchTerm] = useState(searchParams.get("search") || "");
  const [selectedCategory, setSelectedCategory] = useState(
    searchParams.get("category") || "All"
  );
  const [selectedStockStatus, setSelectedStockStatus] = useState(
    searchParams.get("stockStatus") || "All"
  );
  const [minPrice, setMinPrice] = useState(0);
  const [maxPrice, setMaxPrice] = useState(1000);
  const [sortBy, setSortBy] = useState(searchParams.get("sort") || "newest");
  const [currentPage, setCurrentPage] = useState(
    parseInt(searchParams.get("page")) || 1
  );
  
  // UI state
  const [isFilterOpen, setIsFilterOpen] = useState(false);
  
  const debouncedSearch = useDebounce(searchTerm, 500);
  const debouncedMinPrice = useDebounce(minPrice, 500);
  const debouncedMaxPrice = useDebounce(maxPrice, 500);
  const pageSize = 12;

  // Stock status options
  const stockStatusOptions = [
    { value: "All", label: "All Products", icon: null, color: "", bgColor: "" },
    { value: "InStock", label: "In Stock", icon: CheckCircleIcon, color: "text-green-500", bgColor: "bg-green-500/10" },
    { value: "LowStock", label: "Low Stock", icon: ExclamationTriangleIcon, color: "text-orange-500", bgColor: "bg-orange-500/10" },
    { value: "PreOrder", label: "Pre-Order", icon: ClockIcon, color: "text-blue-500", bgColor: "bg-blue-500/10" },
    { value: "BackOrder", label: "Back Order", icon: ArrowPathIcon, color: "text-purple-500", bgColor: "bg-purple-500/10" },
    { value: "OutOfStock", label: "Out of Stock", icon: NoSymbolIcon, color: "text-red-500", bgColor: "bg-red-500/10" }, // ✅ استخدام NoSymbolIcon
  ];

  // Load categories
  useEffect(() => {
    const loadCategories = async () => {
      try {
        const data = await getCategories();
        if (data && Array.isArray(data)) {
          setCategories(["All", ...data]);
        }
      } catch (error) {
        console.error("Error loading categories:", error);
      }
    };
    loadCategories();
  }, []);

  // Load products with filtering and pagination
  const loadProducts = useCallback(async () => {
    setLoading(true);
    try {
      const params = {
        search: debouncedSearch,
        category: selectedCategory,
        page: currentPage,
        pageSize,
        sortBy,
        minPrice: debouncedMinPrice,
        maxPrice: debouncedMaxPrice,
        stockStatus: selectedStockStatus !== "All" ? selectedStockStatus : null,
      };
      
      const response = await getFilteredProducts(params);
      
      if (response && response.products) {
        setProducts(response.products);
        setTotalPages(response.totalPages || 0);
        setTotalCount(response.totalCount || 0);
      } else {
        setProducts([]);
        setTotalPages(0);
        setTotalCount(0);
      }
    } catch (error) {
      console.error("Error loading products:", error);
      setProducts([]);
      setTotalPages(0);
      setTotalCount(0);
    } finally {
      setLoading(false);
    }
  }, [debouncedSearch, selectedCategory, currentPage, sortBy, debouncedMinPrice, debouncedMaxPrice, selectedStockStatus, pageSize]);

  useEffect(() => {
    loadProducts();
  }, [loadProducts]);

  // Update URL parameters
  useEffect(() => {
    const newParams = new URLSearchParams();
    if (debouncedSearch) newParams.set("search", debouncedSearch);
    if (selectedCategory !== "All") newParams.set("category", selectedCategory);
    if (selectedStockStatus !== "All") newParams.set("stockStatus", selectedStockStatus);
    if (currentPage !== 1) newParams.set("page", currentPage);
    if (sortBy !== "newest") newParams.set("sort", sortBy);
    if (minPrice > 0) newParams.set("minPrice", minPrice);
    if (maxPrice < 1000) newParams.set("maxPrice", maxPrice);
    
    setSearchParams(newParams, { replace: true });
  }, [debouncedSearch, selectedCategory, selectedStockStatus, currentPage, sortBy, minPrice, maxPrice, setSearchParams]);

  const handleCategoryChange = (category) => {
    setSelectedCategory(category);
    setCurrentPage(1);
    setIsFilterOpen(false);
  };

  const handleStockStatusChange = (status) => {
    setSelectedStockStatus(status);
    setCurrentPage(1);
  };

  const handleSortChange = (e) => {
    setSortBy(e.target.value);
    setCurrentPage(1);
  };

  const handleMinPriceChange = (value) => {
    setMinPrice(parseInt(value));
    setCurrentPage(1);
  };

  const handleMaxPriceChange = (value) => {
    setMaxPrice(parseInt(value));
    setCurrentPage(1);
  };

  const handlePageChange = (newPage) => {
    setCurrentPage(newPage);
    window.scrollTo({ top: 0, behavior: "smooth" });
  };

  const clearFilters = () => {
    setSearchTerm("");
    setSelectedCategory("All");
    setSelectedStockStatus("All");
    setMinPrice(0);
    setMaxPrice(1000);
    setSortBy("newest");
    setCurrentPage(1);
  };

  const hasActiveFilters = searchTerm || selectedCategory !== "All" || selectedStockStatus !== "All" || minPrice > 0 || maxPrice < 1000 || sortBy !== "newest";

  // Sort options
  const sortOptions = [
    { value: "newest", label: "Newest First" },
    { value: "price_asc", label: "Price: Low to High" },
    { value: "price_desc", label: "Price: High to Low" },
    { value: "popular", label: "Most Popular" },
    { value: "rating", label: "Best Rating" },
  ];

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 pb-24 md:pb-8">
      {/* Header */}
      <div className="mb-8">
        <h1 className="text-3xl font-bold gradient-text mb-2">Products</h1>
        <p className="text-gray-400">
          Discover our collection of IoT devices and robotics components
        </p>
      </div>

      {/* Search and Filter Bar */}
      <div className="flex flex-col md:flex-row gap-4 mb-8">
        <form onSubmit={(e) => e.preventDefault()} className="flex-1 relative">
          <MagnifyingGlassIcon className="absolute left-3 top-1/2 transform -translate-y-1/2 h-5 w-5 text-gray-400" />
          <input
            type="text"
            placeholder="Search products..."
            value={searchTerm}
            onChange={(e) => {
              setSearchTerm(e.target.value);
              setCurrentPage(1);
            }}
            className="w-full pl-10 pr-4 py-3 bg-gray-800 border border-gray-700 rounded-lg focus:outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20 transition-all"
          />
          {searchTerm && (
            <button
              type="button"
              onClick={() => setSearchTerm("")}
              className="absolute right-3 top-1/2 transform -translate-y-1/2"
            >
              <XMarkIcon className="h-5 w-5 text-gray-400 hover:text-gray-300" />
            </button>
          )}
        </form>

        <button
          onClick={() => setIsFilterOpen(!isFilterOpen)}
          className="md:hidden flex items-center justify-center gap-2 bg-gray-800 px-4 py-3 rounded-lg hover:bg-gray-700 transition-colors"
        >
          <FunnelIcon className="h-5 w-5" />
          Filters
          {hasActiveFilters && (
            <span className="ml-1 w-2 h-2 bg-indigo-500 rounded-full"></span>
          )}
        </button>

        {/* Sort Dropdown */}
        <select
          value={sortBy}
          onChange={handleSortChange}
          className="px-4 py-3 bg-gray-800 border border-gray-700 rounded-lg focus:outline-none focus:border-indigo-500 cursor-pointer"
        >
          {sortOptions.map((option) => (
            <option key={option.value} value={option.value}>
              {option.label}
            </option>
          ))}
        </select>
      </div>

      <div className="flex flex-col md:flex-row gap-8">
        {/* Filters Sidebar */}
        <div
          className={`${isFilterOpen ? "block" : "hidden"} md:block w-full md:w-80 space-y-6`}
        >
          <div className="bg-gray-800/50 backdrop-blur-sm rounded-xl p-5 sticky top-24">
            <div className="flex justify-between items-center mb-4">
              <h3 className="font-semibold text-lg">Filters</h3>
              {hasActiveFilters && (
                <button
                  onClick={clearFilters}
                  className="text-sm text-indigo-400 hover:text-indigo-300 transition-colors"
                >
                  Clear all
                </button>
              )}
            </div>

            <div className="space-y-6">
              {/* Categories */}
              <div>
                <h4 className="font-medium mb-3 text-gray-300">Categories</h4>
                <div className="space-y-2 max-h-48 overflow-y-auto">
                  {categories.map((category) => (
                    <label
                      key={category}
                      className="flex items-center space-x-3 cursor-pointer group p-2 rounded-lg transition-all hover:bg-gray-700/50"
                    >
                      <input
                        type="radio"
                        name="category"
                        checked={selectedCategory === category}
                        onChange={() => handleCategoryChange(category)}
                        className="w-4 h-4 text-indigo-500 focus:ring-indigo-500 focus:ring-offset-0"
                      />
                      <span className="text-gray-300 group-hover:text-indigo-400 transition-colors">
                        {category === "All" ? "All Categories" : category}
                      </span>
                    </label>
                  ))}
                </div>
              </div>

              {/* Stock Status Filter */}
              <div>
                <h4 className="font-medium mb-3 text-gray-300">Stock Status</h4>
                <div className="space-y-2">
                  {stockStatusOptions.map((status) => {
                    const Icon = status.icon;
                    const isSelected = selectedStockStatus === status.value;
                    return (
                      <label
                        key={status.value}
                        className={`flex items-center space-x-3 cursor-pointer group p-2 rounded-lg transition-all ${
                          isSelected 
                            ? `${status.bgColor} border border-indigo-500/30` 
                            : "hover:bg-gray-700/50"
                        }`}
                      >
                        <input
                          type="radio"
                          name="stockStatus"
                          checked={isSelected}
                          onChange={() => handleStockStatusChange(status.value)}
                          className="w-4 h-4 text-indigo-500 focus:ring-indigo-500 focus:ring-offset-0"
                        />
                        {Icon && <Icon className={`h-5 w-5 ${status.color}`} />}
                        <span className={`flex-1 transition-colors ${
                          isSelected 
                            ? "text-indigo-400 font-medium" 
                            : "text-gray-300 group-hover:text-indigo-400"
                        }`}>
                          {status.label}
                        </span>
                      </label>
                    );
                  })}
                </div>
              </div>

              {/* Price Range */}
              <div>
                <h4 className="font-medium mb-3 text-gray-300">Price Range</h4>
                <div className="space-y-4">
                  <div>
                    <label className="text-sm text-gray-400 mb-1 block">Min Price</label>
                    <input
                      type="range"
                      min="0"
                      max="1000"
                      step="10"
                      value={minPrice}
                      onChange={(e) => handleMinPriceChange(e.target.value)}
                      className="w-full h-2 bg-gray-700 rounded-lg appearance-none cursor-pointer accent-indigo-500"
                    />
                    <div className="text-sm text-indigo-400 mt-1">${minPrice}</div>
                  </div>
                  
                  <div>
                    <label className="text-sm text-gray-400 mb-1 block">Max Price</label>
                    <input
                      type="range"
                      min="0"
                      max="1000"
                      step="10"
                      value={maxPrice}
                      onChange={(e) => handleMaxPriceChange(e.target.value)}
                      className="w-full h-2 bg-gray-700 rounded-lg appearance-none cursor-pointer accent-indigo-500"
                    />
                    <div className="text-sm text-indigo-400 mt-1">${maxPrice}</div>
                  </div>
                  
                  <div className="flex justify-between text-sm text-gray-400 pt-2 border-t border-gray-700">
                    <span>Min: ${minPrice}</span>
                    <span>Max: ${maxPrice}</span>
                  </div>
                </div>
              </div>

              {/* Active Filters Summary */}
              {hasActiveFilters && (
                <div>
                  <h4 className="font-medium mb-2 text-gray-300">Active Filters</h4>
                  <div className="flex flex-wrap gap-2">
                    {searchTerm && (
                      <span className="text-xs bg-indigo-500/20 text-indigo-400 px-2 py-1 rounded-full flex items-center gap-1">
                        <MagnifyingGlassIcon className="h-3 w-3" />
                        {searchTerm}
                      </span>
                    )}
                    {selectedCategory !== "All" && (
                      <span className="text-xs bg-indigo-500/20 text-indigo-400 px-2 py-1 rounded-full">
                        {selectedCategory}
                      </span>
                    )}
                    {selectedStockStatus !== "All" && (
                      <span className="text-xs bg-indigo-500/20 text-indigo-400 px-2 py-1 rounded-full flex items-center gap-1">
                        {stockStatusOptions.find(s => s.value === selectedStockStatus)?.label}
                      </span>
                    )}
                    {minPrice > 0 && (
                      <span className="text-xs bg-indigo-500/20 text-indigo-400 px-2 py-1 rounded-full">
                        Min: ${minPrice}
                      </span>
                    )}
                    {maxPrice < 1000 && (
                      <span className="text-xs bg-indigo-500/20 text-indigo-400 px-2 py-1 rounded-full">
                        Max: ${maxPrice}
                      </span>
                    )}
                  </div>
                </div>
              )}
            </div>
          </div>
        </div>

        {/* Products Grid */}
        <div className="flex-1">
          {loading ? (
            <div className="flex justify-center py-12">
              <div className="w-12 h-12 border-4 border-indigo-500 border-t-transparent rounded-full animate-spin" />
            </div>
          ) : products.length === 0 ? (
            <motion.div
              initial={{ opacity: 0 }}
              animate={{ opacity: 1 }}
              className="text-center py-16 bg-gray-800/30 rounded-xl"
            >
              <NoSymbolIcon className="h-16 w-16 text-gray-600 mx-auto mb-4" />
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
              {/* Results info */}
              <div className="flex justify-between items-center mb-4 flex-wrap gap-2">
                <p className="text-gray-400">
                  Found <span className="text-white font-medium">{totalCount}</span> products
                </p>
                <p className="text-gray-500 text-sm">
                  Page {currentPage} of {totalPages}
                </p>
              </div>

              {/* Products Grid */}
              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6">
                <AnimatePresence mode="wait">
                  {products.map((product, index) => (
                    <ProductCard
                      key={product.id}
                      product={product}
                      index={index}
                    />
                  ))}
                </AnimatePresence>
              </div>

              {/* Pagination */}
              {totalPages > 1 && (
                <div className="flex justify-center gap-2 mt-12">
                  <button
                    onClick={() => handlePageChange(currentPage - 1)}
                    disabled={currentPage === 1}
                    className="p-2 rounded-lg bg-gray-800 disabled:opacity-50 disabled:cursor-not-allowed hover:bg-gray-700 transition-colors"
                  >
                    <ChevronLeftIcon className="h-5 w-5" />
                  </button>
                  
                  <div className="flex gap-2">
                    {Array.from({ length: Math.min(5, totalPages) }, (_, i) => {
                      let pageNum;
                      if (totalPages <= 5) {
                        pageNum = i + 1;
                      } else if (currentPage <= 3) {
                        pageNum = i + 1;
                      } else if (currentPage >= totalPages - 2) {
                        pageNum = totalPages - 4 + i;
                      } else {
                        pageNum = currentPage - 2 + i;
                      }
                      
                      return (
                        <button
                          key={pageNum}
                          onClick={() => handlePageChange(pageNum)}
                          className={`px-4 py-2 rounded-lg transition-colors ${
                            currentPage === pageNum
                              ? "bg-indigo-500 text-white"
                              : "bg-gray-800 hover:bg-gray-700"
                          }`}
                        >
                          {pageNum}
                        </button>
                      );
                    })}
                  </div>
                  
                  <button
                    onClick={() => handlePageChange(currentPage + 1)}
                    disabled={currentPage === totalPages}
                    className="p-2 rounded-lg bg-gray-800 disabled:opacity-50 disabled:cursor-not-allowed hover:bg-gray-700 transition-colors"
                  >
                    <ChevronRightIcon className="h-5 w-5" />
                  </button>
                </div>
              )}
            </>
          )}
        </div>
      </div>
    </div>
  );
};

export default ProductsPage;