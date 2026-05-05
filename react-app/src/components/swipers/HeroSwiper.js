import React, { useEffect, useState } from "react";
import { Swiper, SwiperSlide } from "swiper/react";
import { Autoplay, Pagination, Navigation, EffectFade } from "swiper/modules";
import { Link } from "react-router-dom";
import { motion } from "framer-motion";
import LoadingSpinner from "../common/LoadingSpinner";
import { getActiveHeroSlides } from "../../api/heroSlidesApi";

import "swiper/css";
import "swiper/css/pagination";
import "swiper/css/navigation";
import "swiper/css/effect-fade";

const mockSlides = [
  {
    id: 1,
    title: "Welcome to Debug IoT",
    subtitle: "Your IoT & Robotics Hub",
    description: "Discover the latest in IoT devices, robotics kits, and electronic components",
    imageUrl: "https://images.unsplash.com/photo-1581092335871-4d2da3b0c2c7?w=1200",
    ctaText: "Shop Now",
    ctaLink: "/products",
    gradient: "linear-gradient(135deg, rgba(0,0,0,0.7) 0%, rgba(0,0,0,0.3) 100%)"
  },
  {
    id: 2,
    title: "Robotics Kits",
    subtitle: "Build Your Own Robot",
    description: "Complete robotics kits for beginners and professionals",
    imageUrl: "https://images.unsplash.com/photo-1581092336005-5b2b0b9f7b3c?w=1200",
    ctaText: "Explore",
    ctaLink: "/products?category=Robotics%20Kits",
    gradient: "linear-gradient(135deg, rgba(0,0,0,0.7) 0%, rgba(0,0,0,0.3) 100%)"
  },
  {
    id: 3,
    title: "Electronic Components",
    subtitle: "Premium Quality Parts",
    description: "Sensors, microcontrollers, transistors and more for your projects",
    imageUrl: "https://images.unsplash.com/photo-1581092335871-4d2da3b0c2c7?w=1200",
    ctaText: "Browse Components",
    ctaLink: "/products",
    gradient: "linear-gradient(135deg, rgba(0,0,0,0.7) 0%, rgba(0,0,0,0.3) 100%)"
  }
];

const mapSlideToComponentFormat = (apiSlide) => {
  return {
    id: apiSlide.id,
    title: apiSlide.title || "Debug IoT",
    subtitle: apiSlide.subtitle || "Electronics & Components",
    description: apiSlide.description || apiSlide.shortDescription || "Discover our collection",
    imageUrl: apiSlide.imageUrl || apiSlide.image || "https://images.unsplash.com/photo-1581092335871-4d2da3b0c2c7?w=1200",
    ctaText: apiSlide.buttonText || apiSlide.ctaText || "Shop Now",
    ctaLink: apiSlide.buttonLink || apiSlide.ctaLink || "/products",
    gradient: apiSlide.gradient || "linear-gradient(135deg, rgba(0,0,0,0.7) 0%, rgba(0,0,0,0.3) 100%)",
    order: apiSlide.order || 0
  };
};

const HeroSwiper = () => {
  const [slides, setSlides] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const loadSlides = async () => {
      try {
        setLoading(true);
        const apiSlides = await getActiveHeroSlides();
        
        if (apiSlides && Array.isArray(apiSlides) && apiSlides.length > 0) {
          const formattedSlides = apiSlides
            .filter(slide => slide.isActive !== false)
            .sort((a, b) => (a.order || 0) - (b.order || 0))
            .map(mapSlideToComponentFormat);
          setSlides(formattedSlides);
        } else {
          setSlides(mockSlides);
        }
      } catch (err) {
        console.error("Error loading hero slides:", err);
        setSlides(mockSlides);
      } finally {
        setLoading(false);
      }
    };

    loadSlides();
  }, []);

  if (loading) {
    return (
      <div className="flex items-center justify-center h-[500px] md:h-[600px] bg-gray-900">
        <LoadingSpinner size="lg" />
      </div>
    );
  }

  if (!slides.length) {
    return null;
  }

  return (
    <div className="hero-swiper-container relative z-10">
      <Swiper
        modules={[Autoplay, Pagination, Navigation, EffectFade]}
        effect="fade"
        spaceBetween={0}
        slidesPerView={1}
        navigation
        pagination={{ clickable: true }}
        autoplay={{
          delay: 5000,
          disableOnInteraction: false,
          pauseOnMouseEnter: true,
        }}
        loop={true}
        className="hero-swiper h-[500px] md:h-[600px]"
      >
        {slides.map((slide, index) => (
          <SwiperSlide key={slide.id || index}>
            <div className="relative h-full w-full overflow-hidden">
              <div className="absolute inset-0">
                <img
                  src={slide.imageUrl}
                  alt={slide.title}
                  className="w-full h-full object-cover"
                  loading={index === 0 ? "eager" : "lazy"}
                />
                <div className="absolute inset-0" style={{ background: slide.gradient }} />
                <div className="absolute inset-0 bg-black/30" />
              </div>

              <div className="relative h-full flex items-center z-10">
                <div className="max-w-7xl mx-auto px-4 w-full">
                  <motion.div
                    initial={{ opacity: 0, y: 30 }}
                    animate={{ opacity: 1, y: 0 }}
                    transition={{ duration: 0.8, delay: index * 0.2 }}
                    className="max-w-2xl"
                  >
                    {slide.subtitle && (
                      <span className="inline-block px-3 py-1 bg-white/20 backdrop-blur-sm rounded-full text-sm font-semibold text-white mb-4">
                        {slide.subtitle}
                      </span>
                    )}
                    <h1 className="text-4xl md:text-6xl font-bold text-white mb-4 leading-tight">
                      {slide.title}
                    </h1>
                    {slide.description && (
                      <p className="text-lg text-gray-200 mb-8 leading-relaxed">
                        {slide.description}
                      </p>
                    )}
                    <Link
                      to={slide.ctaLink}
                      className="inline-flex items-center gap-2 bg-white text-gray-900 px-6 py-3 rounded-lg font-semibold hover:scale-105 transition transform hover:shadow-xl"
                    >
                      {slide.ctaText}
                      <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 5l7 7-7 7" />
                      </svg>
                    </Link>
                  </motion.div>
                </div>
              </div>
            </div>
          </SwiperSlide>
        ))}
      </Swiper>
    </div>
  );
};

export default HeroSwiper;