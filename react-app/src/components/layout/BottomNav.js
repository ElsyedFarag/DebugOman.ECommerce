import React from "react";
import { NavLink, useNavigate } from "react-router-dom";
import { motion } from "framer-motion";
import { useCart } from "../../contexts/CartContext";
import { useAuth } from "../../contexts/AuthContext";
import { useWishlist } from "../../contexts/WishlistContext";
import {
  HomeIcon,
  ShoppingBagIcon,
  HeartIcon,
  UserIcon,
  ShoppingCartIcon,
} from "@heroicons/react/24/outline";
import {
  HomeIcon as HomeIconSolid,
  ShoppingBagIcon as ShoppingBagIconSolid,
  HeartIcon as HeartIconSolid,
  UserIcon as UserIconSolid,
} from "@heroicons/react/24/solid";

const BottomNav = () => {
  const { cartCount } = useCart();
  const { isAuthenticated } = useAuth();
  const { wishlistCount } = useWishlist();
  const navigate = useNavigate();

  const navItems = [
    { path: "/", label: "Home", icon: HomeIcon, activeIcon: HomeIconSolid },
    { path: "/products", label: "Shop", icon: ShoppingBagIcon, activeIcon: ShoppingBagIconSolid },
    { path: "/favorites", label: "Wishlist", icon: HeartIcon, activeIcon: HeartIconSolid },
    { path: isAuthenticated ? "/profile" : "/login", label: "Account", icon: UserIcon, activeIcon: UserIconSolid },
  ];

  return (
    <div className="bottom-nav block md:hidden">
      <div className="flex items-center justify-around px-4 py-2">
        {navItems.map((item) => (
          <NavLink
            key={item.path}
            to={item.path}
            className={({ isActive }) =>
              `flex flex-col items-center justify-center py-1 px-3 rounded-lg transition-all duration-200 relative ${
                isActive ? "text-indigo-400" : "text-gray-400 hover:text-gray-300"
              }`
            }
          >
            {({ isActive }) => (
              <>
                {isActive ? (
                  <motion.div 
                    initial={{ scale: 0.8 }} 
                    animate={{ scale: 1 }} 
                    transition={{ type: "spring", stiffness: 300 }}
                  >
                    <item.activeIcon className="h-6 w-6" />
                  </motion.div>
                ) : (
                  <item.icon className="h-6 w-6" />
                )}
                <span className="text-xs mt-1">{item.label}</span>
                {item.label === "Wishlist" && wishlistCount > 0 && (
                  <motion.span 
                    initial={{ scale: 0 }} 
                    animate={{ scale: 1 }} 
                    className="absolute -top-1 right-1/4 bg-gradient-to-r from-red-500 to-pink-500 text-white text-xs rounded-full h-5 w-5 flex items-center justify-center shadow-lg"
                  >
                    {wishlistCount > 9 ? "9+" : wishlistCount}
                  </motion.span>
                )}
              </>
            )}
          </NavLink>
        ))}
        
        <button 
          onClick={() => navigate("/cart")} 
          className="flex flex-col items-center justify-center py-1 px-3 rounded-lg text-gray-400 hover:text-gray-300 transition-all duration-200 relative"
        >
          <ShoppingCartIcon className="h-6 w-6" />
          {cartCount > 0 && (
            <motion.span 
              initial={{ scale: 0 }} 
              animate={{ scale: 1 }} 
              className="absolute -top-1 right-1 bg-gradient-to-r from-indigo-600 to-purple-600 text-white text-xs rounded-full h-5 w-5 flex items-center justify-center shadow-lg"
            >
              {cartCount > 9 ? "9+" : cartCount}
            </motion.span>
          )}
          <span className="text-xs mt-1">Cart</span>
        </button>
      </div>
    </div>
  );
};

export default BottomNav;