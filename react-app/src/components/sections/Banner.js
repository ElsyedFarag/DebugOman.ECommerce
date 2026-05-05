import React, { useEffect, useState } from "react";
import { motion } from "framer-motion";
import { Link } from "react-router-dom";
import LoadingSpinner from "../common/LoadingSpinner";
import { getActiveBanners } from "../../api/bannersApi";

const mockBanners = [
  {
    id: 1,
    title: "Summer Sale!",
    subtitle: "Up to 50% Off",
    description: "Get the best deals on IoT devices and robotics kits. Limited time offer!",
    buttonText: "Shop Sale",
    buttonLink: "/products",
    gradient: "from-orange-600 to-red-600",
    imageUrl: null
  },
  {
    id: 2,
    title: "New Arrivals",
    subtitle: "Latest IoT Devices",
    description: "Discover the newest microcontrollers and sensors for your projects",
    buttonText: "Explore Now",
    buttonLink: "/products?sort=newest",
    gradient: "from-blue-600 to-indigo-600",
    imageUrl: null
  }
];

const mapBannerToComponentFormat = (apiBanner) => {
  return {
    id: apiBanner.id,
    title: apiBanner.title || "Special Offer",
    subtitle: apiBanner.subtitle || "Limited Time",
    description: apiBanner.description || "Check out our latest products",
    buttonText: apiBanner.buttonText || "Shop Now",
    buttonLink: apiBanner.buttonLink || "/products",
    gradient: apiBanner.gradient || "from-indigo-600 to-purple-600",
    imageUrl: apiBanner.imageUrl || null,
  };
};

const Banner = () => {
  const [banners, setBanners] = useState([]);
  const [loading, setLoading] = useState(true);
  const [currentIndex, setCurrentIndex] = useState(0);

  useEffect(() => {
    const loadBanners = async () => {
      try {
        setLoading(true);
        const apiBanners = await getActiveBanners();
        
        if (apiBanners && Array.isArray(apiBanners) && apiBanners.length > 0) {
          const formattedBanners = apiBanners.map(mapBannerToComponentFormat);
          setBanners(formattedBanners);
        } else {
          setBanners(mockBanners);
        }
      } catch (err) {
        console.error("Error loading banners:", err);
        setBanners(mockBanners);
      } finally {
        setLoading(false);
      }
    };

    loadBanners();
  }, []);

  useEffect(() => {
    if (banners.length <= 1) return;

    const interval = setInterval(() => {
      setCurrentIndex((prevIndex) => (prevIndex + 1) % banners.length);
    }, 5000);

    return () => clearInterval(interval);
  }, [banners.length]);

  const goToPrevious = () => {
    setCurrentIndex((prevIndex) => (prevIndex - 1 + banners.length) % banners.length);
  };

  const goToNext = () => {
    setCurrentIndex((prevIndex) => (prevIndex + 1) % banners.length);
  };

  if (loading) {
    return (
      <section className="py-12 w-full">
        <div className="flex items-center justify-center min-h-[300px] bg-gray-800/50 rounded-2xl">
          <LoadingSpinner size="md" />
        </div>
      </section>
    );
  }

  if (!banners.length) {
    return null;
  }

  const currentBanner = banners[currentIndex];

  return (
    <section className="py-12 w-full">
      <motion.div
        initial={{ opacity: 0, scale: 0.95 }}
        whileInView={{ opacity: 1, scale: 1 }}
        viewport={{ once: true }}
        transition={{ duration: 0.5 }}
        className="relative overflow-hidden rounded-2xl p-8 md:p-12 text-center bg-gradient-to-r shadow-2xl"
        style={{
          backgroundImage: currentBanner.imageUrl ? `url(${currentBanner.imageUrl})` : undefined,
          backgroundSize: "cover",
          backgroundPosition: "center",
        }}
      >
        {!currentBanner.imageUrl && (
          <div className={`absolute inset-0 bg-gradient-to-r ${currentBanner.gradient}`} />
        )}
        
        {currentBanner.imageUrl && (
          <div className="absolute inset-0 bg-black/50" />
        )}
        
        <div className="absolute -top-40 -right-40 w-80 h-80 bg-white/10 rounded-full blur-3xl"></div>
        <div className="absolute -bottom-40 -left-40 w-80 h-80 bg-white/10 rounded-full blur-3xl"></div>

        <div className="relative z-10">
          {currentBanner.subtitle && (
            <motion.span
              initial={{ opacity: 0, y: 20 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ delay: 0.2 }}
              className="inline-block px-3 py-1 bg-white/20 backdrop-blur-sm rounded-full text-sm font-semibold text-white mb-4"
            >
              {currentBanner.subtitle}
            </motion.span>
          )}
          
          <motion.h2
            initial={{ opacity: 0, y: 20 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ delay: 0.3 }}
            className="text-3xl md:text-5xl font-bold text-white mb-4"
          >
            {currentBanner.title}
          </motion.h2>
          
          {currentBanner.description && (
            <motion.p
              initial={{ opacity: 0, y: 20 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ delay: 0.4 }}
              className="text-white/80 mb-6 max-w-2xl mx-auto text-lg"
            >
              {currentBanner.description}
            </motion.p>
          )}
          
          <motion.div
            initial={{ opacity: 0, y: 20 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ delay: 0.5 }}
          >
            <Link
              to={currentBanner.buttonLink}
              className="inline-flex items-center gap-2 bg-white text-gray-900 px-6 py-3 rounded-lg font-semibold hover:bg-gray-100 transition transform hover:scale-105 shadow-lg"
            >
              {currentBanner.buttonText}
              <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 5l7 7-7 7" />
              </svg>
            </Link>
          </motion.div>
        </div>

        {banners.length > 1 && (
          <>
            <button
              onClick={goToPrevious}
              className="absolute left-4 top-1/2 transform -translate-y-1/2 bg-white/20 hover:bg-white/30 rounded-full p-2 transition-all duration-300 z-20"
              aria-label="Previous banner"
            >
              <svg className="w-6 h-6 text-white" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 19l-7-7 7-7" />
              </svg>
            </button>
            <button
              onClick={goToNext}
              className="absolute right-4 top-1/2 transform -translate-y-1/2 bg-white/20 hover:bg-white/30 rounded-full p-2 transition-all duration-300 z-20"
              aria-label="Next banner"
            >
              <svg className="w-6 h-6 text-white" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 5l7 7-7 7" />
              </svg>
            </button>

            <div className="absolute bottom-4 left-1/2 transform -translate-x-1/2 flex gap-2 z-20">
              {banners.map((_, index) => (
                <button
                  key={index}
                  onClick={() => setCurrentIndex(index)}
                  className={`w-2 h-2 rounded-full transition-all duration-300 ${
                    index === currentIndex
                      ? "bg-white w-6"
                      : "bg-white/50 hover:bg-white/80"
                  }`}
                  aria-label={`Go to banner ${index + 1}`}
                />
              ))}
            </div>
          </>
        )}
      </motion.div>
    </section>
  );
};

export default Banner;