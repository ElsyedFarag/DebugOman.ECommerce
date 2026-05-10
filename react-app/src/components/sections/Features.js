import React from "react";
import { motion } from "framer-motion";
import { ShieldCheckIcon, TruckIcon, CreditCardIcon, ChatBubbleLeftRightIcon } from "@heroicons/react/24/outline";

const Features = () => {
  const features = [
    { icon: ShieldCheckIcon, title: "Quality Guaranteed", description: "Premium components tested for reliability", color: "from-blue-500 to-cyan-500" },
    { icon: TruckIcon, title: "Fast Shipping", description: "Free delivery on orders over $50", color: "from-green-500 to-emerald-500" },
    { icon: CreditCardIcon, title: "Secure Payments", description: "100% secure checkout process", color: "from-purple-500 to-pink-500" },
    { icon: ChatBubbleLeftRightIcon, title: "24/7 Support", description: "Expert assistance when you need it", color: "from-orange-500 to-red-500" },
  ];

  return (
    <section className="py-12 w-full">
      <div className="grid grid-cols-2 md:grid-cols-4 gap-6">
        {features.map((feature, index) => (
          <motion.div
            key={feature.title}
            initial={{ opacity: 0, y: 20 }}
            whileInView={{ opacity: 1, y: 0 }}
            transition={{ delay: index * 0.1 }}
            viewport={{ once: true }}
            className="text-center group"
          >
            <div className={`w-12 h-12 mx-auto mb-3 bg-gradient-to-r ${feature.color} rounded-full flex items-center justify-center group-hover:scale-110 transition-transform duration-300 shadow-lg`}>
              <feature.icon className="w-6 h-6 text-white" />
            </div>
            <h3 className="font-semibold text-gray-200">{feature.title}</h3>
            <p className="text-sm text-gray-400">{feature.description}</p>
          </motion.div>
        ))}
      </div>
    </section>
  );
};

export default Features;