import React, { useEffect, useState } from "react";
import { Swiper, SwiperSlide } from "swiper/react";
import { Autoplay } from "swiper/modules";
import { Link } from "react-router-dom";
import { motion } from "framer-motion";
import LoadingSpinner from "../common/LoadingSpinner";
import { getAllCategories } from "../../api/categoriesApi";

import "swiper/css";

const getIconClass = (iconName) => {
  const icons = {
    "bi-cpu": "bi-cpu",
    "bi-robot": "bi-robot",
    "bi-bar-chart": "bi-bar-chart",
    "bi-motherboard": "bi-motherboard",
    "bi-tools": "bi-tools",
    "bi-wifi": "bi-wifi",
    "bi-bluetooth": "bi-bluetooth",
    "bi-sensor": "bi-sensor",
    "bi-microchip": "bi-microchip",
    "bi-transistor": "bi-transistor",
    "bi-battery": "bi-battery",
    "bi-camera": "bi-camera",
    default: "bi-grid"
  };
  return icons[iconName] || icons.default;
};

const getCategoryColor = (index, colorFromApi) => {
  if (colorFromApi) return colorFromApi;
  
  const colors = [
    "#6366f1", "#10b981", "#f59e0b", "#8b5cf6", "#ec4899", "#06b6d4", "#ef4444", "#84cc16", "#d946ef", "#14b8a6",
  ];
  
  return colors[index % colors.length];
};

const mockCategories = [
  { id: 1, name: "IoT Devices", slug: "IoT+Devices", productsCount: 45, color: "#6366f1", icon: "bi-cpu" },
  { id: 2, name: "Robotics Kits", slug: "Robotics+Kits", productsCount: 28, color: "#10b981", icon: "bi-robot" },
  { id: 3, name: "Sensors", slug: "Sensors", productsCount: 67, color: "#f59e0b", icon: "bi-bar-chart" },
  { id: 4, name: "Microcontrollers", slug: "Microcontrollers", productsCount: 34, color: "#8b5cf6", icon: "bi-motherboard" },
  { id: 5, name: "Accessories", slug: "Accessories", productsCount: 56, color: "#ec4899", icon: "bi-tools" },
  { id: 6, name: "Transistors", slug: "Transistors", productsCount: 89, color: "#ef4444", icon: "bi-transistor" }
];

const CategorySwiper = () => {
  const [categories, setCategories] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const loadCategories = async () => {
      try {
        setLoading(true);
        const apiCategories = await getAllCategories();
        
        if (apiCategories && Array.isArray(apiCategories) && apiCategories.length > 0) {
          const formattedCategories = apiCategories.map((cat, index) => ({
            id: cat.id,
            name: cat.name || "Category",
            slug: cat.slug || encodeURIComponent(cat.name || `category-${index}`),
            description: cat.description || "",
            productsCount: cat.productsCount || cat.productCount || 0,
            color: cat.color || getCategoryColor(index),
            icon: cat.icon || getIconClass(cat.icon),
          }));
          setCategories(formattedCategories);
        } else {
          setCategories(mockCategories);
        }
      } catch (err) {
        console.error("Error loading categories:", err);
        setCategories(mockCategories);
      } finally {
        setLoading(false);
      }
    };

    loadCategories();
  }, []);

  if (loading) {
    return (
      <div className="py-12 flex justify-center">
        <LoadingSpinner size="md" />
      </div>
    );
  }

  if (categories.length === 0) {
    return null;
  }

  return (
    <div className="py-8 w-full">
      <div className="text-center mb-8">
        <h2 className="text-2xl md:text-3xl font-bold gradient-text">
          Shop by Category
        </h2>
        <p className="text-gray-400 mt-2">
          Find exactly what you need for your next project
        </p>
      </div>

      <Swiper
        modules={[Autoplay]}
        spaceBetween={16}
        slidesPerView={2}
        autoplay={{
          delay: 3000,
          disableOnInteraction: false,
          pauseOnMouseEnter: true,
        }}
        breakpoints={{
          640: { slidesPerView: 3 },
          768: { slidesPerView: 4 },
          1024: { slidesPerView: 5 },
          1280: { slidesPerView: 6 },
        }}
        className="category-swiper"
      >
        {categories.map((category, index) => (
          <SwiperSlide key={category.id}>
            <motion.div
              initial={{ opacity: 0, y: 20 }}
              whileInView={{ opacity: 1, y: 0 }}
              transition={{ delay: index * 0.05 }}
              viewport={{ once: true }}
              whileHover={{ scale: 1.02 }}
            >
              <Link
                to={`/products?category=${category.slug}`}
                className="group block"
              >
                <div className="bg-gradient-to-br from-gray-800 to-gray-900 rounded-xl p-6 text-center transition-all duration-300 hover:-translate-y-2 border border-gray-700 hover:border-indigo-500/50">
                  <div
                    className="w-16 h-16 mx-auto mb-3 rounded-full flex items-center justify-center transition-all duration-300 group-hover:shadow-lg group-hover:shadow-indigo-500/20"
                    style={{
                      background: `linear-gradient(135deg, ${category.color}, ${category.color}99)`,
                    }}
                  >
                    <i className={`${category.icon} text-white text-2xl`} />
                  </div>
                  <h3 className="font-semibold text-gray-200 group-hover:text-indigo-400 transition-colors">
                    {category.name}
                  </h3>
                  <p className="text-sm text-gray-400 mt-1">
                    {category.productsCount} products
                  </p>
                </div>
              </Link>
            </motion.div>
          </SwiperSlide>
        ))}
      </Swiper>
    </div>
  );
};

export default CategorySwiper;