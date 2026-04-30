import React from "react";
import { Link } from "react-router-dom";
import {
  EnvelopeIcon,
  PhoneIcon,
  MapPinIcon,
} from "@heroicons/react/24/outline";
import { CpuChipIcon } from "@heroicons/react/24/solid";

const Footer = () => {
  return (
    <footer className="bg-gray-900 border-t border-gray-800 mt-auto relative z-10">
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-12">
        <div className="grid grid-cols-1 md:grid-cols-4 gap-8">
          {/* Brand */}
          <div>
            <div className="flex items-center space-x-2 mb-4">
              <CpuChipIcon className="h-8 w-8 text-indigo-500" />
              <span className="text-xl font-bold bg-gradient-to-r from-indigo-400 to-purple-400 bg-clip-text text-transparent">
                IoT Robotics Hub
              </span>
            </div>
            <p className="text-gray-400 text-sm">
              Your one-stop shop for all IoT devices, robotics kits, and
              electronic components.
            </p>
          </div>

          {/* Quick Links */}
          <div>
            <h3 className="font-semibold text-lg mb-4">Quick Links</h3>
            <ul className="space-y-2">
              <li>
                <Link
                  to="/"
                  className="text-gray-400 hover:text-indigo-400 transition-colors"
                >
                  Home
                </Link>
              </li>
              <li>
                <Link
                  to="/products"
                  className="text-gray-400 hover:text-indigo-400 transition-colors"
                >
                  Products
                </Link>
              </li>
              <li>
                <Link
                  to="/about"
                  className="text-gray-400 hover:text-indigo-400 transition-colors"
                >
                  About Us
                </Link>
              </li>
              <li>
                <Link
                  to="/contact"
                  className="text-gray-400 hover:text-indigo-400 transition-colors"
                >
                  Contact
                </Link>
              </li>
            </ul>
          </div>

          {/* Categories */}
          <div>
            <h3 className="font-semibold text-lg mb-4">Categories</h3>
            <ul className="space-y-2">
              <li>
                <Link
                  to="/products?category=IoT%20Devices"
                  className="text-gray-400 hover:text-indigo-400 transition-colors"
                >
                  IoT Devices
                </Link>
              </li>
              <li>
                <Link
                  to="/products?category=Robotics%20Kits"
                  className="text-gray-400 hover:text-indigo-400 transition-colors"
                >
                  Robotics Kits
                </Link>
              </li>
              <li>
                <Link
                  to="/products?category=Sensors"
                  className="text-gray-400 hover:text-indigo-400 transition-colors"
                >
                  Sensors
                </Link>
              </li>
              <li>
                <Link
                  to="/products?category=Microcontrollers"
                  className="text-gray-400 hover:text-indigo-400 transition-colors"
                >
                  Microcontrollers
                </Link>
              </li>
            </ul>
          </div>

          {/* Contact Info */}
          <div>
            <h3 className="font-semibold text-lg mb-4">Contact Us</h3>
            <ul className="space-y-3">
              <li className="flex items-center space-x-3 text-gray-400">
                <EnvelopeIcon className="h-5 w-5" />
                <span>support@iotrobotics.com</span>
              </li>
              <li className="flex items-center space-x-3 text-gray-400">
                <PhoneIcon className="h-5 w-5" />
                <span>+1 (555) 123-4567</span>
              </li>
              <li className="flex items-center space-x-3 text-gray-400">
                <MapPinIcon className="h-5 w-5" />
                <span>123 Tech Valley, Silicon Valley, CA</span>
              </li>
            </ul>
          </div>
        </div>

        <div className="border-t border-gray-800 mt-8 pt-8 text-center text-gray-400 text-sm">
          <p>&copy; 2024 IoT Robotics Hub. All rights reserved.</p>
        </div>
      </div>
    </footer>
  );
};

export default Footer;