// src/pages/AboutPage.jsx
import React from "react";
import { motion } from "framer-motion";
import { 
  CpuChipIcon, 
  RocketLaunchIcon, 
  UsersIcon, 
  GlobeAltIcon, 
  ShieldCheckIcon, 
  TruckIcon,
  ChatBubbleLeftRightIcon
} from "@heroicons/react/24/outline";

const AboutPage = () => {
  const stats = [
    { label: "Products", value: "500+", icon: CpuChipIcon },
    { label: "Happy Customers", value: "10K+", icon: UsersIcon },
    { label: "Countries", value: "50+", icon: GlobeAltIcon },
    { label: "Years Experience", value: "5+", icon: RocketLaunchIcon },
  ];

  const values = [
    { title: "Quality First", icon: ShieldCheckIcon, description: "Premium components verified for reliability and performance" },
    { title: "Fast Shipping", icon: TruckIcon, description: "Quick delivery with real-time tracking worldwide" },
    { title: "24/7 Support", icon: ChatBubbleLeftRightIcon, description: "Expert technical support whenever you need it" },
  ];

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 pb-24 md:pb-8">
      <div className="text-center mb-12">
        <motion.h1 
          initial={{ opacity: 0, y: -30 }} 
          animate={{ opacity: 1, y: 0 }} 
          className="text-4xl md:text-5xl font-bold gradient-text mb-4"
        >
          About Debug IoT
        </motion.h1>
        <motion.p 
          initial={{ opacity: 0 }} 
          animate={{ opacity: 1 }} 
          transition={{ delay: 0.2 }} 
          className="text-gray-400 max-w-2xl mx-auto"
        >
          Your trusted partner in IoT and robotics innovation
        </motion.p>
      </div>

      <div className="grid grid-cols-2 md:grid-cols-4 gap-6 mb-12">
        {stats.map((stat, index) => (
          <motion.div 
            key={stat.label} 
            initial={{ opacity: 0, scale: 0.9 }} 
            whileInView={{ opacity: 1, scale: 1 }} 
            transition={{ delay: index * 0.1 }} 
            className="card p-6 text-center"
          >
            <stat.icon className="h-12 w-12 text-indigo-400 mx-auto mb-3" />
            <div className="text-2xl font-bold text-indigo-400">{stat.value}</div>
            <div className="text-gray-400 text-sm">{stat.label}</div>
          </motion.div>
        ))}
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 gap-8 mb-12">
        <motion.div 
          initial={{ opacity: 0, x: -30 }} 
          whileInView={{ opacity: 1, x: 0 }} 
          className="card p-6"
        >
          <h2 className="text-2xl font-bold mb-4 gradient-text">Our Mission</h2>
          <p className="text-gray-300 leading-relaxed">
            To empower innovators, makers, and engineers with high-quality IoT devices, robotics components, 
            and cutting-edge technology solutions that drive the future of automation and smart living.
          </p>
        </motion.div>
        <motion.div 
          initial={{ opacity: 0, x: 30 }} 
          whileInView={{ opacity: 1, x: 0 }} 
          className="card p-6"
        >
          <h2 className="text-2xl font-bold mb-4 gradient-text">Our Vision</h2>
          <p className="text-gray-300 leading-relaxed">
            To become the global leader in IoT and robotics distribution, making advanced technology accessible 
            to everyone, from hobbyists to professionals.
          </p>
        </motion.div>
      </div>

      <motion.div 
        initial={{ opacity: 0, y: 30 }} 
        whileInView={{ opacity: 1, y: 0 }} 
        className="card p-6 mb-12"
      >
        <h2 className="text-2xl font-bold mb-6 text-center gradient-text">Our Core Values</h2>
        <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
          {values.map((value, index) => (
            <div key={value.title} className="text-center">
              <div className="w-12 h-12 bg-indigo-600/20 rounded-full flex items-center justify-center mx-auto mb-3">
                <value.icon className="h-6 w-6 text-indigo-400" />
              </div>
              <h3 className="font-semibold mb-2 text-white">{value.title}</h3>
              <p className="text-gray-400 text-sm">{value.description}</p>
            </div>
          ))}
        </div>
      </motion.div>

      <motion.div 
        initial={{ opacity: 0, y: 30 }} 
        whileInView={{ opacity: 1, y: 0 }} 
        className="bg-gradient-to-r from-indigo-600/20 to-purple-600/20 rounded-xl p-8 text-center"
      >
        <h2 className="text-2xl font-bold mb-4 gradient-text">Join Our Community</h2>
        <p className="text-gray-300 mb-6">Be part of the IoT revolution. Subscribe to our newsletter for the latest updates and exclusive offers.</p>
        <div className="flex flex-col sm:flex-row gap-4 max-w-md mx-auto">
          <input type="email" placeholder="Enter your email" className="input-field flex-1" />
          <button className="btn-primary px-6 py-2">Subscribe</button>
        </div>
      </motion.div>
    </div>
  );
};

export default AboutPage;