import React, { useState } from "react";
import { motion } from "framer-motion";
import { EnvelopeIcon } from "@heroicons/react/24/outline";
import Button from "../ui/Button";
import toast from "react-hot-toast";
import { validateEmail } from "../../utils/validators";

const Newsletter = () => {
  const [email, setEmail] = useState("");
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!email) {
      toast.error("Please enter your email");
      return;
    }
    
    if (!validateEmail(email)) {
      toast.error("Please enter a valid email address");
      return;
    }
    
    setLoading(true);
    await new Promise(resolve => setTimeout(resolve, 1000));
    toast.success("Subscribed successfully! 🎉");
    setEmail("");
    setLoading(false);
  };

  return (
    <section className="py-12 w-full">
      <motion.div
        initial={{ opacity: 0, y: 30 }}
        whileInView={{ opacity: 1, y: 0 }}
        viewport={{ once: true }}
        className="text-center max-w-4xl mx-auto"
      >
        <h2 className="text-3xl font-bold gradient-text mb-4">Stay Updated</h2>
        <p className="text-gray-400 mb-6 max-w-md mx-auto">
          Subscribe to our newsletter for exclusive deals, new product alerts, and tech insights.
        </p>
        
        <form onSubmit={handleSubmit} className="flex flex-col sm:flex-row gap-4 max-w-md mx-auto">
          <div className="flex-1 relative">
            <EnvelopeIcon className="absolute left-3 top-1/2 transform -translate-y-1/2 h-5 w-5 text-gray-400" />
            <input
              type="email"
              placeholder="Enter your email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              className="input-field pl-10"
              required
            />
          </div>
          <Button type="submit" variant="primary" loading={loading}>
            Subscribe
          </Button>
        </form>
        
        <p className="text-xs text-gray-500 mt-4">
          No spam, unsubscribe at any time.
        </p>
      </motion.div>
    </section>
  );
};

export default Newsletter;