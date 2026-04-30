import React from "react";
import { Swiper, SwiperSlide } from "swiper/react";
import { Autoplay } from "swiper/modules";
import { Link } from "react-router-dom";
import { motion } from "framer-motion";
import { 
  CpuChipIcon, 
  CubeIcon, 
  BoltIcon, 
  SparklesIcon, 
  DevicePhoneMobileIcon, 
  WrenchScrewdriverIcon 
} from "@heroicons/react/24/outline";

import "swiper/css";

const CategorySwiper = () => {
  const categories = [
    { name: "IoT Devices", icon: DevicePhoneMobileIcon, color: "from-blue-500 to-cyan-500", count: 45, description: "Smart home & connected devices" },
    { name: "Robotics Kits", icon: CubeIcon, color: "from-green-500 to-emerald-500", count: 28, description: "Build your own robot" },
    { name: "Sensors", icon: BoltIcon, color: "from-yellow-500 to-orange-500", count: 67, description: "Detection & measurement" },
    { name: "Microcontrollers", icon: CpuChipIcon, color: "from-purple-500 to-pink-500", count: 34, description: "Brain of your projects" },
    { name: "Transistors", icon: SparklesIcon, color: "from-red-500 to-rose-500", count: 89, description: "Amplification & switching" },
    { name: "Accessories", icon: WrenchScrewdriverIcon, color: "from-indigo-500 to-violet-500", count: 56, description: "Tools & components" },
  ];

  return (
    <div className="py-8 w-full">
      <div className="text-center mb-8">
        <h2 className="text-2xl md:text-3xl font-bold gradient-text">Shop by Category</h2>
        <p className="text-gray-400 mt-2">Find exactly what you need for your next project</p>
      </div>

      <div className="w-full">
        <Swiper
          modules={[Autoplay]}
          spaceBetween={16}
          slidesPerView={2}
          autoplay={{
            delay: 3000,
            disableOnInteraction: false,
          }}
          breakpoints={{
            640: { slidesPerView: 3, spaceBetween: 20 },
            768: { slidesPerView: 4, spaceBetween: 20 },
            1024: { slidesPerView: 6, spaceBetween: 24 },
          }}
          className="category-swiper !overflow-visible"
        >
          {categories.map((category, index) => (
            <SwiperSlide key={category.name}>
              <motion.div
                initial={{ opacity: 0, y: 20 }}
                whileInView={{ opacity: 1, y: 0 }}
                transition={{ delay: index * 0.1 }}
                viewport={{ once: true }}
              >
                <Link
                  to={`/products?category=${category.name}`}
                  className="group block"
                >
                  <div className="bg-gradient-to-br from-gray-800 to-gray-900 rounded-xl p-6 text-center transition-all duration-300 hover:transform hover:-translate-y-2 hover:shadow-2xl border border-gray-700 hover:border-indigo-500/50">
                    <div className={`w-16 h-16 mx-auto mb-3 rounded-full bg-gradient-to-r ${category.color} flex items-center justify-center group-hover:scale-110 transition-transform duration-300 shadow-lg`}>
                      <category.icon className="w-8 h-8 text-white" />
                    </div>
                    <h3 className="font-semibold text-gray-200 group-hover:text-indigo-400 transition-colors">
                      {category.name}
                    </h3>
                    <p className="text-xs text-gray-500 mt-1 hidden md:block">{category.description}</p>
                    <p className="text-sm text-gray-500 mt-1">{category.count} products</p>
                  </div>
                </Link>
              </motion.div>
            </SwiperSlide>
          ))}
        </Swiper>
      </div>
    </div>
  );
};

export default CategorySwiper;