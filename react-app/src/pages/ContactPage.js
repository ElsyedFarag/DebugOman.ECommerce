import React, { useState } from "react";
import { motion } from "framer-motion";
import { EnvelopeIcon, PhoneIcon, MapPinIcon, ClockIcon } from "@heroicons/react/24/outline";
import toast from "react-hot-toast";

const ContactPage = () => {
  const [formData, setFormData] = useState({ name: "", email: "", subject: "", message: "" });

  const handleSubmit = (e) => {
    e.preventDefault();
    toast.success("Message sent successfully! We'll get back to you soon.");
    setFormData({ name: "", email: "", subject: "", message: "" });
  };

  const contactInfo = [
    { icon: EnvelopeIcon, title: "Email", details: "support@debugiot.com" },
    { icon: PhoneIcon, title: "Phone", details: "+1 (555) 123-4567" },
    { icon: MapPinIcon, title: "Office", details: "123 Tech Valley, Silicon Valley, CA" },
    { icon: ClockIcon, title: "Hours", details: "Mon-Fri: 9AM - 6PM PST" },
  ];

  const handleChange = (e) => {
    setFormData({ ...formData, [e.target.name]: e.target.value });
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-12 pb-24 md:pb-12">
      <div className="text-center mb-12">
        <h1 className="text-4xl font-bold mb-4">Contact Us</h1>
        <p className="text-xl text-gray-400">Have questions? We're here to help!</p>
      </div>
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-12">
        <motion.div initial={{ opacity: 0, x: -30 }} animate={{ opacity: 1, x: 0 }} className="bg-gray-800 rounded-xl p-8">
          <h2 className="text-2xl font-semibold mb-6">Send us a message</h2>
          <form onSubmit={handleSubmit} className="space-y-6">
            <input type="text" name="name" placeholder="Your Name" required value={formData.name} onChange={handleChange} className="input-field" />
            <input type="email" name="email" placeholder="Email Address" required value={formData.email} onChange={handleChange} className="input-field" />
            <input type="text" name="subject" placeholder="Subject" required value={formData.subject} onChange={handleChange} className="input-field" />
            <textarea name="message" rows="5" placeholder="Message" required value={formData.message} onChange={handleChange} className="input-field resize-none" />
            <button type="submit" className="w-full btn-primary py-3">Send Message</button>
          </form>
        </motion.div>
        <motion.div initial={{ opacity: 0, x: 30 }} animate={{ opacity: 1, x: 0 }}>
          <div className="bg-gray-800 rounded-xl p-8">
            <h2 className="text-2xl font-semibold mb-6">Get in Touch</h2>
            <div className="space-y-6">
              {contactInfo.map((info) => (
                <div key={info.title} className="flex items-center space-x-4">
                  <info.icon className="h-6 w-6 text-indigo-400" />
                  <div><h3 className="font-semibold">{info.title}</h3><p className="text-gray-400">{info.details}</p></div>
                </div>
              ))}
            </div>
          </div>
        </motion.div>
      </div>
    </div>
  );
};

export default ContactPage;