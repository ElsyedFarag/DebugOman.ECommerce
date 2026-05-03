import React from "react";
import { Swiper, SwiperSlide } from "swiper/react";
import { Autoplay, Pagination, Navigation, EffectFade } from "swiper/modules";
import { Link } from "react-router-dom";
import { motion } from "framer-motion";

import "swiper/css";
import "swiper/css/pagination";
import "swiper/css/navigation";
import "swiper/css/effect-fade";

const HeroSwiper = () => {
  const slides = [
    {
      id: 1,
      title: "Next-Gen IoT Solutions",
      subtitle: "Transform your home with cutting-edge smart devices",
      description:
        "Experience the future of connected living with our premium IoT products",
      image: "https://images.unsplash.com/photo-1558002038-1055907df827?w=1200",
      ctaText: "Shop IoT Devices",
      ctaLink: "/products?category=IoT%20Devices",
      gradient: "from-blue-600/80 to-cyan-600/80",
    },
    {
      id: 2,
      title: "Build Your Own Robot",
      subtitle: "Complete robotics kits for all skill levels",
      description:
        "From beginners to experts, find the perfect robotics kit for your next project",
      image: "https://images.unsplash.com/photo-1553406830-ef951cbb812a?w=1200",
      ctaText: "Explore Robotics",
      ctaLink: "/products?category=Robotics%20Kits",
      gradient: "from-green-600/80 to-emerald-600/80",
    },
    {
      id: 3,
      title: "Premium Components",
      subtitle: "High-quality electronic components for professionals",
      description:
        "Sensors, microcontrollers, transistors, and more - all in one place",
      image:
        "https://images.unsplash.com/photo-1581092335871-4b4f0d6f4d5b?w=1200",
      ctaText: "Browse Components",
      ctaLink: "/products",
      gradient: "from-purple-600/80 to-pink-600/80",
    },
    {
      id: 4,
      title: "Smart Home Automation",
      subtitle: "Control everything from your smartphone",
      description:
        "Create the perfect smart home ecosystem with our IoT devices",
      image: "https://images.unsplash.com/photo-1558002038-1055907df827?w=1200",
      ctaText: "Discover Smart Home",
      ctaLink: "/products?category=IoT%20Devices",
      gradient: "from-orange-600/80 to-red-600/80",
    },
  ];

  return (
      <div
      className="hero-swiper-container"
      style={{ position: "relative", zIndex: 1 }}  // تأكد من أن هذا 1
    >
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
        style={{ position: "relative", zIndex: 1 }}  // تأكد من أن هذا 1
      >
        {slides.map((slide, index) => (
          <SwiperSlide key={slide.id}>
            <div
              className="relative h-full w-full overflow-hidden"
              style={{ position: "relative", zIndex: 1 }}
            >
              {/* Background Image */}
              <div className="absolute inset-0">
                <img
                  src={slide.image}
                  alt={slide.title}
                  className="w-full h-full object-cover"
                />
                <div
                  className={`absolute inset-0 bg-gradient-to-r ${slide.gradient}`}
                />
                <div className="absolute inset-0 bg-black/40" />
              </div>

              {/* Content */}
              <div
                className="relative h-full flex items-center"
                style={{ position: "relative", zIndex: 2 }}
              >
                <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 w-full">
                  <motion.div
                    initial={{ opacity: 0, y: 30 }}
                    animate={{ opacity: 1, y: 0 }}
                    transition={{ duration: 0.8, delay: index * 0.2 }}
                    className="max-w-2xl"
                  >
                    <span className="inline-block px-3 py-1 bg-white/20 backdrop-blur-sm rounded-full text-sm font-semibold mb-4">
                      {slide.subtitle}
                    </span>
                    <h1 className="text-4xl md:text-6xl font-bold text-white mb-4 leading-tight">
                      {slide.title}
                    </h1>
                    <p className="text-lg md:text-xl text-gray-200 mb-8">
                      {slide.description}
                    </p>
                    <Link
                      to={slide.ctaLink}
                      className="inline-flex items-center gap-2 bg-white text-gray-900 px-6 py-3 rounded-lg font-semibold hover:bg-gray-100 transition-all transform hover:scale-105 shadow-lg group"
                    >
                      {slide.ctaText}
                      <svg
                        className="w-5 h-5 group-hover:translate-x-1 transition-transform"
                        fill="none"
                        stroke="currentColor"
                        viewBox="0 0 24 24"
                      >
                        <path
                          strokeLinecap="round"
                          strokeLinejoin="round"
                          strokeWidth={2}
                          d="M17 8l4 4m0 0l-4 4m4-4H3"
                        />
                      </svg>
                    </Link>
                  </motion.div>
                </div>
              </div>

              {/* Scroll Indicator */}
              <div className="absolute bottom-8 left-1/2 transform -translate-x-1/2 animate-bounce hidden md:block">
                <div className="w-6 h-10 border-2 border-white rounded-full flex justify-center">
                  <div className="w-1 h-3 bg-white rounded-full mt-2 animate-pulse"></div>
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