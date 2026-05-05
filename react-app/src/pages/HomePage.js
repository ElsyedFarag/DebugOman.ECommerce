import React, { useEffect, useState } from "react";
import HeroSwiper from "../components/swipers/HeroSwiper";
import CategorySwiper from "../components/swipers/CategorySwiper";
import ProductSwiper from "../components/swipers/ProductSwiper";
import Features from "../components/sections/Features";
import Newsletter from "../components/sections/Newsletter";
import Banner from "../components/sections/Banner";
import LoadingSpinner from "../components/common/LoadingSpinner";

import {
  getFeaturedProducts,
  getProductsByCategory,
  getBestSellers,
  getNewArrivals,
} from "../api/productsApi";

const HomePage = () => {
  const [featured, setFeatured] = useState([]);
  const [iot, setIot] = useState([]);
  const [robotics, setRobotics] = useState([]);
  const [best, setBest] = useState([]);
  const [newP, setNewP] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const load = async () => {
      try {
        const [f, i, r, b, n] = await Promise.all([
          getFeaturedProducts(),
          getProductsByCategory("IoT Devices"),
          getProductsByCategory("Robotics Kits"),
          getBestSellers(),
          getNewArrivals(),
        ]);

        setFeatured(Array.isArray(f) ? f : []);
        setIot(Array.isArray(i) ? i : []);
        setRobotics(Array.isArray(r) ? r : []);
        setBest(Array.isArray(b) ? b : []);
        setNewP(Array.isArray(n) ? n : []);
      } catch (error) {
        console.error("Error loading home page data:", error);
      } finally {
        setLoading(false);
      }
    };

    load();
  }, []);

  if (loading) {
    return (
      <div className="flex items-center justify-center min-h-[60vh]">
        <LoadingSpinner size="lg" />
      </div>
    );
  }

  return (
    <div className="w-full overflow-x-hidden">
      <HeroSwiper />

      <div className="container mx-auto px-4">
        <Features />
        <CategorySwiper />
      </div>

      {featured.length > 0 && (
        <div className="container mx-auto px-4">
          <ProductSwiper
            title="🔥 Featured Products"
            products={featured}
            viewAllLink="/products"
          />
        </div>
      )}

      {iot.length > 0 && (
        <div className="container mx-auto px-4">
          <ProductSwiper
            title="💡 IoT Devices"
            products={iot}
            viewAllLink="/products?category=IoT%20Devices"
          />
        </div>
      )}

      <div className="container mx-auto px-4">
        <Banner />
      </div>

      {robotics.length > 0 && (
        <div className="container mx-auto px-4">
          <ProductSwiper
            title="🤖 Robotics Kits"
            products={robotics}
            viewAllLink="/products?category=Robotics%20Kits"
          />
        </div>
      )}

      {best.length > 0 && (
        <div className="container mx-auto px-4">
          <ProductSwiper
            title="⭐ Best Sellers"
            products={best}
            viewAllLink="/products"
          />
        </div>
      )}

      {newP.length > 0 && (
        <div className="container mx-auto px-4">
          <ProductSwiper
            title="✨ New Arrivals"
            products={newP}
            viewAllLink="/products"
          />
        </div>
      )}

      <div className="container mx-auto px-4">
        <Newsletter />
      </div>
    </div>
  );
};

export default HomePage;