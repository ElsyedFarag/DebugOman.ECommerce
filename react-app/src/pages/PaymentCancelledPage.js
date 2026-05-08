// src/pages/PaymentCancelled.jsx
import React from "react";
import { Link } from "react-router-dom";
import { XCircleIcon, ArrowLeftIcon } from "@heroicons/react/24/outline";

const PaymentCancelled = () => {
  return (
    <div className="max-w-2xl mx-auto px-4 py-16 text-center">
      <XCircleIcon className="h-24 w-24 text-yellow-500 mx-auto mb-4" />
      <h1 className="text-3xl font-bold mb-4 text-yellow-500">Payment Cancelled</h1>
      <p className="text-gray-400 mb-8">
        You have cancelled the payment process. No charges have been made.
      </p>
      <div className="space-x-4">
        <Link to="/cart" className="bg-indigo-600 hover:bg-indigo-700 text-white font-semibold py-3 px-6 rounded-lg inline-block transition-colors">
          <ArrowLeftIcon className="h-5 w-5 inline-block mr-2" />
          Return to Cart
        </Link>
        <Link to="/products" className="bg-gray-700 hover:bg-gray-600 text-white font-semibold py-3 px-6 rounded-lg inline-block transition-colors">
          Continue Shopping
        </Link>
      </div>
    </div>
  );
};

export default PaymentCancelled;