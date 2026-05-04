import React from "react";
import { motion } from "framer-motion";
import { CpuChipIcon, UsersIcon, GlobeAltIcon, RocketLaunchIcon } from "@heroicons/react/24/outline";

const AboutPage = () => {
  const values = [
    { icon: CpuChipIcon, title: "Innovation", description: "Cutting-edge technology for modern projects" },
    { icon: UsersIcon, title: "Community", description: "Building a global maker community" },
    { icon: GlobeAltIcon, title: "Global Reach", description: "Shipping worldwide with fast delivery" },
    { icon: RocketLaunchIcon, title: "Growth", description: "Constantly expanding our product range" },
  ];

  return (
    <div className="pb-24 md:pb-8">
      <section className="relative bg-gradient-to-r from-indigo-900/50 to-purple-900/50 py-20">
        <div className="max-w-4xl mx-auto text-center px-4">
          <h1 className="text-4xl md:text-5xl font-bold mb-6">About Debug IoT</h1>
          <p className="text-xl text-gray-300">Empowering innovators and makers since 2024 with premium electronic components.</p>
        </div>
      </section>
      <section className="py-16">
        <div className="max-w-4xl mx-auto px-4 text-center">
          <h2 className="text-3xl font-bold mb-6">Our Mission</h2>
          <p className="text-lg text-gray-300">To democratize access to cutting-edge technology by providing high-quality components and exceptional support to makers worldwide.</p>
        </div>
      </section>
      <section className="py-16 bg-gray-800/30">
        <div className="max-w-7xl mx-auto px-4">
          <h2 className="text-3xl font-bold text-center mb-12">Our Values</h2>
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-8">
            {values.map((value, index) => (
              <motion.div key={value.title} initial={{ opacity: 0, y: 30 }} whileInView={{ opacity: 1, y: 0 }} transition={{ delay: index * 0.1 }} className="text-center">
                <div className="bg-indigo-600/20 w-20 h-20 rounded-full flex items-center justify-center mx-auto mb-4"><value.icon className="h-10 w-10 text-indigo-400" /></div>
                <h3 className="text-xl font-semibold mb-2">{value.title}</h3>
                <p className="text-gray-400">{value.description}</p>
              </motion.div>
            ))}
          </div>
        </div>
      </section>
    </div>
  );
};

export default AboutPage;