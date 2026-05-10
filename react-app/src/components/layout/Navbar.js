import React, { useState, useEffect, useRef, useCallback, useMemo } from "react";
import { Link, useNavigate } from "react-router-dom";
import { motion, AnimatePresence } from "framer-motion";
import { useCart } from "../../contexts/CartContext";
import { useAuth } from "../../contexts/AuthContext";
import { useWishlist } from "../../contexts/WishlistContext";
import { useDebounce } from "../../hooks/useDebounce";
import AuthModal from "../forms/AuthModal";
import Portal from "../common/Portal";
import toast from "react-hot-toast";
import { searchProducts } from "../../api/productsApi";
import { getAllCategories } from "../../api/categoriesApi";
import {
  ShoppingCartIcon,
  UserIcon,
  XMarkIcon,
  Bars3Icon,
  MagnifyingGlassIcon,
  ChevronDownIcon,
  CpuChipIcon,
  HeartIcon,
  DevicePhoneMobileIcon,
  CubeIcon,
  BoltIcon,
  SparklesIcon,
  WrenchScrewdriverIcon,
  HomeIcon,
  InformationCircleIcon,
  EnvelopeIcon
} from "@heroicons/react/24/outline";

const getCategoryIcon = (iconName, index) => {
  const icons = {
    'bi-cpu': CpuChipIcon,
    'bi-robot': CubeIcon,
    'bi-bar-chart': BoltIcon,
    'bi-motherboard': CpuChipIcon,
    'bi-tools': WrenchScrewdriverIcon,
    'bi-wifi': DevicePhoneMobileIcon,
    'bi-bluetooth': DevicePhoneMobileIcon,
    'bi-sensor': BoltIcon,
    'bi-microchip': CpuChipIcon,
    'bi-transistor': SparklesIcon,
  };
  
  if (icons[iconName]) return icons[iconName];
  const defaultIcons = [CpuChipIcon, CubeIcon, BoltIcon, SparklesIcon, DevicePhoneMobileIcon, WrenchScrewdriverIcon];
  return defaultIcons[index % defaultIcons.length];
};

const getCategoryColor = (colorFromApi, index) => {
  if (colorFromApi) return colorFromApi;
  const colors = [
    "from-blue-500 to-cyan-500", "from-green-500 to-emerald-500", "from-yellow-500 to-orange-500",
    "from-purple-500 to-pink-500", "from-red-500 to-rose-500", "from-indigo-500 to-violet-500",
  ];
  return colors[index % colors.length];
};

const Navbar = () => {
  const { cartCount } = useCart();
  const { user, logout, isAuthenticated } = useAuth();
  const { wishlistCount } = useWishlist();
  const navigate = useNavigate();
  
  const [isMenuOpen, setIsMenuOpen] = useState(false);
  const [searchQuery, setSearchQuery] = useState("");
  const [searchResults, setSearchResults] = useState([]);
  const [isSearchOpen, setIsSearchOpen] = useState(false);
  const [openMegaMenu, setOpenMegaMenu] = useState(false);
  const [isAuthModalOpen, setIsAuthModalOpen] = useState(false);
  const [isSearching, setIsSearching] = useState(false);
  const [megaMenuPosition, setMegaMenuPosition] = useState({ top: 0, left: 0 });
  const [isUserDropdownOpen, setIsUserDropdownOpen] = useState(false);
  const [userDropdownPosition, setUserDropdownPosition] = useState({ top: 0, right: 0 });
  const [categories, setCategories] = useState([]);
  
  const userButtonRef = useRef(null);
  const searchRef = useRef(null);
  const megaMenuRef = useRef(null);
  const debouncedSearch = useDebounce(searchQuery, 300);

  // Load categories
  useEffect(() => {
    const loadCategories = async () => {
      try {
        const data = await getAllCategories();
        if (data && Array.isArray(data) && data.length > 0) {
          const formattedCategories = data.map((cat, index) => ({
            id: cat.id,
            name: cat.name,
            slug: cat.slug || encodeURIComponent(cat.name),
            description: cat.description || `Shop ${cat.name}`,
            count: cat.productsCount || 0,
            icon: getCategoryIcon(cat.icon, index),
            color: getCategoryColor(cat.color, index),
          }));
          setCategories(formattedCategories);
        } else {
          setCategories([
            { id: 1, name: "IoT Devices", slug: "IoT+Devices", icon: DevicePhoneMobileIcon, color: "from-blue-500 to-cyan-500", count: 45, description: "Smart home & connected devices" },
            { id: 2, name: "Robotics Kits", slug: "Robotics+Kits", icon: CubeIcon, color: "from-green-500 to-emerald-500", count: 28, description: "Build your own robot" },
            { id: 3, name: "Sensors", slug: "Sensors", icon: BoltIcon, color: "from-yellow-500 to-orange-500", count: 67, description: "Detection & measurement" },
            { id: 4, name: "Microcontrollers", slug: "Microcontrollers", icon: CpuChipIcon, color: "from-purple-500 to-pink-500", count: 34, description: "Brain of your projects" },
            { id: 5, name: "Accessories", slug: "Accessories", icon: WrenchScrewdriverIcon, color: "from-indigo-500 to-violet-500", count: 56, description: "Tools & components" },
          ]);
        }
      } catch (error) {
        console.error("Error loading categories:", error);
      }
    };
    loadCategories();
  }, []);

  // Search functionality
  useEffect(() => {
    const performSearch = async () => {
      if (debouncedSearch.trim().length >= 2) {
        setIsSearching(true);
        try {
          const results = await searchProducts(debouncedSearch);
          setSearchResults(Array.isArray(results) ? results.slice(0, 6) : []);
          setIsSearchOpen(true);
        } catch (error) {
          console.error("Search error:", error);
          setSearchResults([]);
        } finally {
          setIsSearching(false);
        }
      } else {
        setSearchResults([]);
        setIsSearchOpen(false);
      }
    };
    performSearch();
  }, [debouncedSearch]);

  // Click outside handlers
  useEffect(() => {
    const handleClickOutside = (event) => {
      if (isUserDropdownOpen && userButtonRef.current && !userButtonRef.current.contains(event.target)) {
        setIsUserDropdownOpen(false);
      }
      if (openMegaMenu && megaMenuRef.current && !megaMenuRef.current.contains(event.target)) {
        setOpenMegaMenu(false);
      }
      if (isSearchOpen && searchRef.current && !searchRef.current.contains(event.target)) {
        setIsSearchOpen(false);
      }
    };
    document.addEventListener("mousedown", handleClickOutside);
    return () => document.removeEventListener("mousedown", handleClickOutside);
  }, [isUserDropdownOpen, openMegaMenu, isSearchOpen]);

  // Position calculations
  useEffect(() => {
    if (isUserDropdownOpen && userButtonRef.current) {
      const rect = userButtonRef.current.getBoundingClientRect();
      setUserDropdownPosition({
        top: rect.bottom + window.scrollY + 8,
        right: window.innerWidth - rect.right + window.scrollX,
      });
    }
    if (openMegaMenu) {
      const button = document.querySelector("#mega-menu-button");
      if (button) {
        const rect = button.getBoundingClientRect();
        setMegaMenuPosition({
          top: rect.bottom + window.scrollY,
          left: rect.left + window.scrollX,
        });
      }
    }
  }, [isUserDropdownOpen, openMegaMenu]);

  const handleLogout = () => {
    setIsUserDropdownOpen(false);
    logout();
    toast.success("Logged out successfully 👋");
    navigate("/");
  };

  const handleSearchSubmit = (e) => {
    e.preventDefault();
    if (searchQuery.trim()) {
      navigate(`/products?search=${encodeURIComponent(searchQuery.trim())}`);
      setIsSearchOpen(false);
      setSearchQuery("");
    }
  };

  const handleResultClick = (productId) => {
    navigate(`/product/${productId}`);
    setIsSearchOpen(false);
    setSearchQuery("");
    setSearchResults([]);
  };

  const UserDropdownContent = useMemo(() => () => (
    <motion.div
      initial={{ opacity: 0, scale: 0.95, y: -10 }}
      animate={{ opacity: 1, scale: 1, y: 0 }}
      exit={{ opacity: 0, scale: 0.95, y: -10 }}
      className="w-72 bg-gray-800 rounded-xl shadow-2xl border border-gray-700 overflow-hidden"
    >
      <div className="p-4 border-b border-gray-700 bg-gradient-to-r from-gray-800 to-gray-800/50">
        <div className="flex items-center gap-3">
          <div className="w-12 h-12 rounded-full bg-gradient-to-r from-indigo-500 to-purple-500 flex items-center justify-center shadow-lg">
            <UserIcon className="h-6 w-6 text-white" />
          </div>
          <div className="flex-1">
            <p className="text-sm font-semibold text-gray-200">{user?.name || "User"}</p>
            <p className="text-xs text-gray-400 truncate">{user?.email || "user@example.com"}</p>
          </div>
        </div>
      </div>
      <div className="p-2">
        <Link to="/profile" onClick={() => setIsUserDropdownOpen(false)} className="flex items-center gap-3 px-3 py-2.5 text-gray-300 hover:bg-gray-700 rounded-lg transition-colors group">
          <UserIcon className="h-5 w-5 group-hover:text-indigo-400" />
          <span className="flex-1">My Profile</span>
        </Link>
        <Link to="/orders" onClick={() => setIsUserDropdownOpen(false)} className="flex items-center gap-3 px-3 py-2.5 text-gray-300 hover:bg-gray-700 rounded-lg transition-colors group">
          <ShoppingCartIcon className="h-5 w-5 group-hover:text-indigo-400" />
          <span className="flex-1">My Orders</span>
        </Link>
        <Link to="/favorites" onClick={() => setIsUserDropdownOpen(false)} className="flex items-center gap-3 px-3 py-2.5 text-gray-300 hover:bg-gray-700 rounded-lg transition-colors group">
          <HeartIcon className="h-5 w-5 group-hover:text-red-400" />
          <span className="flex-1">My Favorites</span>
          {wishlistCount > 0 && <span className="text-xs bg-red-500/20 text-red-400 px-2 py-0.5 rounded-full">{wishlistCount}</span>}
        </Link>
      </div>
      <div className="p-2 border-t border-gray-700">
        <button onClick={handleLogout} className="flex items-center gap-3 w-full px-3 py-2.5 text-red-400 hover:bg-red-500/10 rounded-lg transition-colors group">
          <svg className="h-5 w-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M17 16l4-4m0 0l-4-4m4 4H7m6 4v1a3 3 0 01-3 3H6a3 3 0 01-3-3V7a3 3 0 013-3h4a3 3 0 013 3v1" />
          </svg>
          <span className="flex-1 text-left">Sign Out</span>
        </button>
      </div>
    </motion.div>
  ), [user, wishlistCount, handleLogout]);

  const MegaMenuContent = useMemo(() => () => (
    <motion.div
      initial={{ opacity: 0, y: -10 }}
      animate={{ opacity: 1, y: 0 }}
      exit={{ opacity: 0, y: -10 }}
      style={{ position: "fixed", top: megaMenuPosition.top, left: megaMenuPosition.left, zIndex: 999999 }}
      className="w-screen max-w-5xl bg-gray-800/95 backdrop-blur-xl rounded-xl shadow-2xl border border-gray-700 overflow-hidden"
    >
      <div className="grid grid-cols-4 gap-0">
        <div className="col-span-3 p-6">
          <h3 className="text-sm font-semibold text-gray-400 uppercase tracking-wider mb-4">Shop by Category</h3>
          <div className="grid grid-cols-3 gap-4">
            {categories.map((category, index) => (
              <motion.div key={category.id} initial={{ opacity: 0, x: -20 }} animate={{ opacity: 1, x: 0 }} transition={{ delay: index * 0.05 }}>
                <Link to={`/products?category=${encodeURIComponent(category.slug || category.name)}`} onClick={() => setOpenMegaMenu(false)} className="flex items-start gap-3 p-3 rounded-lg hover:bg-gray-700 transition-all group">
                  <div className={`w-10 h-10 rounded-lg bg-gradient-to-r ${category.color} flex items-center justify-center group-hover:scale-110 transition-transform`}>
                    <category.icon className="w-5 h-5 text-white" />
                  </div>
                  <div className="flex-1">
                    <div className="font-semibold text-gray-200">{category.name}</div>
                    <div className="text-xs text-gray-500">{category.description}</div>
                    <div className="text-xs text-indigo-400 mt-1">{category.count} products</div>
                  </div>
                </Link>
              </motion.div>
            ))}
          </div>
        </div>
        <div className="col-span-1 bg-gray-900/50 p-6 border-l border-gray-700">
          <h3 className="text-sm font-semibold text-gray-400 uppercase tracking-wider mb-4">Quick Links</h3>
          <div className="space-y-3">
            <Link to="/products" onClick={() => setOpenMegaMenu(false)} className="block text-gray-300 hover:text-indigo-400 transition-colors">All Products</Link>
            <Link to="/favorites" onClick={() => setOpenMegaMenu(false)} className="block text-gray-300 hover:text-indigo-400 transition-colors">My Favorites</Link>
            <Link to="/about" onClick={() => setOpenMegaMenu(false)} className="block text-gray-300 hover:text-indigo-400 transition-colors">About Us</Link>
            <Link to="/contact" onClick={() => setOpenMegaMenu(false)} className="block text-gray-300 hover:text-indigo-400 transition-colors">Contact</Link>
          </div>
        </div>
      </div>
    </motion.div>
  ), [categories, megaMenuPosition]);

  return (
    <>
      <nav className="relative z-50">
        {/* Main Navbar */}
        <div className="bg-gray-900/95 backdrop-blur-xl border-b border-gray-800 sticky top-0 z-50">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
            <div className="flex justify-between items-center h-16">
              {/* Logo */}
              <Link to="/" className="flex items-center space-x-2 group flex-shrink-0">
                <motion.div whileHover={{ rotate: 360 }} transition={{ duration: 0.5 }} className="relative">
                  <CpuChipIcon className="h-8 w-8 text-indigo-500" />
                  <div className="absolute -inset-1 bg-indigo-500/20 rounded-full blur group-hover:opacity-100 opacity-0 transition-opacity duration-300"></div>
                </motion.div>
                <div className="hidden sm:block">
                  <span className="text-xl font-bold gradient-text">Debug IoT</span>
                  <p className="text-xs text-gray-500 hidden lg:block">Electronics & Components</p>
                </div>
              </Link>

              {/* Search Bar - Desktop */}
              <div className="hidden lg:flex flex-1 max-w-2xl mx-6" ref={searchRef}>
                <form onSubmit={handleSearchSubmit} className="relative w-full">
                  <input
                    type="text"
                    value={searchQuery}
                    onChange={(e) => setSearchQuery(e.target.value)}
                    placeholder="Search 500+ products..."
                    className="w-full bg-gray-800/50 border border-gray-700 rounded-lg pl-12 pr-20 py-2 text-gray-200 placeholder-gray-400 focus:outline-none focus:border-indigo-500 focus:ring-2 focus:ring-indigo-500/20 transition-all"
                  />
                  <MagnifyingGlassIcon className="absolute left-4 top-1/2 transform -translate-y-1/2 h-5 w-5 text-gray-400" />
                  <kbd className="absolute right-3 top-1/2 transform -translate-y-1/2 text-xs text-gray-500 bg-gray-700 px-2 py-1 rounded hidden lg:block">⌘K</kbd>
                  
                  <AnimatePresence>
                    {isSearchOpen && (searchResults.length > 0 || isSearching) && (
                      <motion.div
                        initial={{ opacity: 0, y: -10 }}
                        animate={{ opacity: 1, y: 0 }}
                        exit={{ opacity: 0, y: -10 }}
                        className="absolute top-full left-0 right-0 mt-2 bg-gray-800 rounded-lg shadow-2xl border border-gray-700 overflow-hidden z-[999999]"
                      >
                        {isSearching ? (
                          <div className="p-4 text-center">
                            <div className="spinner-sm mx-auto"></div>
                            <p className="text-gray-400 mt-2">Searching...</p>
                          </div>
                        ) : (
                          <>
                            {searchResults.map((product) => (
                              <button
                                key={product.id}
                                onClick={() => handleResultClick(product.id)}
                                className="w-full text-left p-3 hover:bg-gray-700 transition-colors flex items-center gap-3 border-b border-gray-700"
                              >
                                <img src={product.image} alt={product.name} className="w-12 h-12 object-cover rounded" />
                                <div className="flex-1">
                                  <div className="font-semibold text-gray-200">{product.name}</div>
                                  <div className="text-sm text-gray-400">{product.category}</div>
                                  <div className="text-indigo-400 font-semibold">${product.price}</div>
                                </div>
                              </button>
                            ))}
                            <button
                              onClick={handleSearchSubmit}
                              className="w-full p-3 bg-indigo-600/20 hover:bg-indigo-600/30 text-indigo-400 text-center font-semibold"
                            >
                              View all results for "{searchQuery}" →
                            </button>
                          </>
                        )}
                      </motion.div>
                    )}
                  </AnimatePresence>
                </form>
              </div>

              {/* Right Icons */}
              <div className="flex items-center space-x-2">
                <button
                  onClick={() => setIsSearchOpen(!isSearchOpen)}
                  className="lg:hidden text-gray-300 hover:text-indigo-400 p-2 rounded-lg hover:bg-gray-800"
                >
                  <MagnifyingGlassIcon className="h-5 w-5" />
                </button>
                
                {isAuthenticated ? (
                  <div className="relative">
                    <button
                      ref={userButtonRef}
                      onClick={() => setIsUserDropdownOpen(!isUserDropdownOpen)}
                      className="flex items-center gap-2 text-gray-300 hover:text-indigo-400 p-2 rounded-lg hover:bg-gray-800"
                    >
                      <div className="w-8 h-8 rounded-full bg-gradient-to-r from-indigo-500 to-purple-500 flex items-center justify-center">
                        <span className="text-sm font-semibold text-white">{user?.name?.charAt(0)?.toUpperCase() || "U"}</span>
                      </div>
                      <span className="hidden md:inline text-sm">{user?.name?.split(" ")[0] || "User"}</span>
                      <ChevronDownIcon className={`h-4 w-4 transition-transform ${isUserDropdownOpen ? "rotate-180" : ""}`} />
                    </button>
                  </div>
                ) : (
                  <button onClick={() => setIsAuthModalOpen(true)} className="text-gray-300 hover:text-indigo-400 p-2 rounded-lg hover:bg-gray-800">
                    <UserIcon className="h-5 w-5" />
                  </button>
                )}

                <Link to="/favorites" className="relative text-gray-300 hover:text-red-400 p-2 rounded-lg hover:bg-gray-800">
                  <HeartIcon className="h-5 w-5" />
                  {wishlistCount > 0 && (
                    <span className="absolute -top-1 -right-1 bg-gradient-to-r from-red-500 to-pink-500 text-white text-xs rounded-full h-5 w-5 flex items-center justify-center shadow-lg">
                      {wishlistCount}
                    </span>
                  )}
                </Link>

                <Link to="/cart" className="hidden md:block relative text-gray-300 hover:text-indigo-400 p-2 rounded-lg hover:bg-gray-800">
                  <ShoppingCartIcon className="h-5 w-5" />
                  {cartCount > 0 && (
                    <span className="absolute -top-1 -right-1 bg-gradient-to-r from-indigo-600 to-purple-600 text-white text-xs rounded-full h-5 w-5 flex items-center justify-center shadow-lg">
                      {cartCount > 99 ? "99+" : cartCount}
                    </span>
                  )}
                </Link>

                <button
                  onClick={() => setIsMenuOpen(!isMenuOpen)}
                  className="lg:hidden text-gray-300 p-2 rounded-lg hover:bg-gray-800"
                >
                  {isMenuOpen ? <XMarkIcon className="h-6 w-6" /> : <Bars3Icon className="h-6 w-6" />}
                </button>
              </div>
            </div>

            {/* Mobile Search */}
            <AnimatePresence>
              {isSearchOpen && (
                <motion.div
                  initial={{ opacity: 0, height: 0 }}
                  animate={{ opacity: 1, height: "auto" }}
                  exit={{ opacity: 0, height: 0 }}
                  className="lg:hidden py-4 border-t border-gray-800"
                >
                  <form onSubmit={handleSearchSubmit} className="relative">
                    <input
                      type="text"
                      value={searchQuery}
                      onChange={(e) => setSearchQuery(e.target.value)}
                      placeholder="Search products..."
                      className="w-full bg-gray-800 border border-gray-700 rounded-lg pl-10 pr-4 py-2 text-gray-200 focus:outline-none focus:border-indigo-500"
                      autoFocus
                    />
                    <MagnifyingGlassIcon className="absolute left-3 top-1/2 transform -translate-y-1/2 h-5 w-5 text-gray-400" />
                  </form>
                </motion.div>
              )}
            </AnimatePresence>

            {/* Mobile Menu */}
            <AnimatePresence>
              {isMenuOpen && (
                <motion.div
                  initial={{ opacity: 0, height: 0 }}
                  animate={{ opacity: 1, height: "auto" }}
                  exit={{ opacity: 0, height: 0 }}
                  className="lg:hidden py-4 border-t border-gray-800 max-h-[calc(100vh-120px)] overflow-y-auto"
                >
                  <div className="space-y-2">
                    <div className="text-gray-400 text-sm font-semibold px-3 py-2">Categories</div>
                    {categories.map((category) => (
                      <Link
                        key={category.id}
                        to={`/products?category=${encodeURIComponent(category.slug || category.name)}`}
                        onClick={() => setIsMenuOpen(false)}
                        className="flex items-center gap-3 px-3 py-2 text-gray-300 hover:bg-gray-800 rounded-lg"
                      >
                        <div className={`w-8 h-8 rounded-lg bg-gradient-to-r ${category.color} flex items-center justify-center`}>
                          <category.icon className="w-4 h-4 text-white" />
                        </div>
                        <div>
                          <div className="font-medium">{category.name}</div>
                          <div className="text-xs text-gray-500">{category.count} products</div>
                        </div>
                      </Link>
                    ))}
                    <Link to="/favorites" onClick={() => setIsMenuOpen(false)} className="flex items-center gap-3 px-3 py-2 text-gray-300 hover:bg-gray-800 rounded-lg mt-4 border-t border-gray-800 pt-4">
                      <HeartIcon className="h-5 w-5 text-red-400" />
                      <div>
                        <div className="font-medium">My Favorites</div>
                        <div className="text-xs text-gray-500">{wishlistCount} items saved</div>
                      </div>
                    </Link>
                    <div className="border-t border-gray-800 pt-3 mt-3">
                      <Link to="/" className="block px-3 py-2 text-gray-300 hover:bg-gray-800 rounded-lg" onClick={() => setIsMenuOpen(false)}>Home</Link>
                      <Link to="/products" className="block px-3 py-2 text-gray-300 hover:bg-gray-800 rounded-lg" onClick={() => setIsMenuOpen(false)}>All Products</Link>
                      <Link to="/about" className="block px-3 py-2 text-gray-300 hover:bg-gray-800 rounded-lg" onClick={() => setIsMenuOpen(false)}>About</Link>
                      <Link to="/contact" className="block px-3 py-2 text-gray-300 hover:bg-gray-800 rounded-lg" onClick={() => setIsMenuOpen(false)}>Contact</Link>
                    </div>
                  </div>
                </motion.div>
              )}
            </AnimatePresence>
          </div>
        </div>

        {/* Bottom Navigation Bar - Desktop */}
        <div className="hidden lg:block border-t border-gray-800 bg-gray-900/30 backdrop-blur-sm">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
            <div className="flex items-center justify-between h-12 text-sm">
              <div className="flex items-center space-x-6">
                <div ref={megaMenuRef}>
                  <button
                    id="mega-menu-button"
                    onClick={() => setOpenMegaMenu(!openMegaMenu)}
                    className="flex items-center gap-2 px-4 py-2 bg-indigo-600/20 hover:bg-indigo-600/30 rounded-lg transition-all border border-indigo-500/30"
                  >
                    <Bars3Icon className="h-5 w-5 text-indigo-400" />
                    <span className="text-indigo-400 font-medium">Categories</span>
                    <ChevronDownIcon className={`h-4 w-4 text-indigo-400 transition-transform ${openMegaMenu ? "rotate-180" : ""}`} />
                  </button>
                </div>
                <div className="h-6 w-px bg-gray-700"></div>
                <Link to="/" className="text-gray-400 hover:text-indigo-400 flex items-center gap-2">
                  <HomeIcon className="h-4 w-4" /> Home
                </Link>
                <Link to="/products" className="text-gray-400 hover:text-indigo-400">All Products</Link>
                <Link to="/favorites" className="text-gray-400 hover:text-red-400 flex items-center gap-2">
                  <HeartIcon className="h-4 w-4" /> Favorites
                </Link>
                <Link to="/about" className="text-gray-400 hover:text-indigo-400 flex items-center gap-2">
                  <InformationCircleIcon className="h-4 w-4" /> About
                </Link>
                <Link to="/contact" className="text-gray-400 hover:text-indigo-400 flex items-center gap-2">
                  <EnvelopeIcon className="h-4 w-4" /> Contact
                </Link>
              </div>
              <div className="text-gray-500 text-xs">🔥 Free shipping on orders over $50 | 🚀 Express delivery available</div>
            </div>
          </div>
        </div>
      </nav>

      {/* Portals */}
      <AnimatePresence>
        {isUserDropdownOpen && (
          <Portal selector="portal-root">
            <div style={{ position: "fixed", top: userDropdownPosition.top, right: userDropdownPosition.right, zIndex: 99999999 }}>
              <UserDropdownContent />
            </div>
          </Portal>
        )}
      </AnimatePresence>
      
      <AnimatePresence>
        {openMegaMenu && (
          <Portal selector="portal-root">
            <>
              <div className="fixed inset-0 bg-black/50 z-[999998]" onClick={() => setOpenMegaMenu(false)} />
              <MegaMenuContent />
            </>
          </Portal>
        )}
      </AnimatePresence>

      <AuthModal isOpen={isAuthModalOpen} onClose={() => setIsAuthModalOpen(false)} />
    </>
  );
};

export default Navbar;