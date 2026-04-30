import React from "react";
import HeroSwiper from "../components/swipers/HeroSwiper";
import CategorySwiper from "../components/swipers/CategorySwiper";
import ProductSwiper from "../components/swipers/ProductSwiper";
import Features from "../components/sections/Features";
import Newsletter from "../components/sections/Newsletter";
import Banner from "../components/sections/Banner";
import { products } from "../data/products";

const HomePage = () => {
  const featuredProducts = [...products]
    .sort((a, b) => b.rating - a.rating)
    .slice(0, 8);
  const iotDevices = products
    .filter((p) => p.category === "IoT Devices")
    .slice(0, 8);
  const roboticsKits = products
    .filter((p) => p.category === "Robotics Kits")
    .slice(0, 8);
  const bestSellers = [...products]
    .sort((a, b) => b.reviews - a.reviews)
    .slice(0, 8);
  const newArrivals = [...products].reverse().slice(0, 8);

  return (
    <div className="w-full overflow-x-hidden">
      <HeroSwiper />

      <div className="container mx-auto px-4 sm:px-6 lg:px-8">
        <Features />
        <CategorySwiper />
      </div>

      <div className="container mx-auto px-4 sm:px-6 lg:px-8">
        <ProductSwiper
          title="🔥 Featured Products"
          products={featuredProducts}
          viewAllLink="/products"
          subtitle="Hand-picked top-rated products for your projects"
        />
      </div>

      <div className="container mx-auto px-4 sm:px-6 lg:px-8">
        <ProductSwiper
          title="💡 Smart IoT Devices"
          products={iotDevices}
          viewAllLink="/products?category=IoT%20Devices"
          subtitle="Connect and control your world"
        />
      </div>

      <div className="container mx-auto px-4 sm:px-6 lg:px-8">
        <Banner />
      </div>

      <div className="container mx-auto px-4 sm:px-6 lg:px-8">
        <ProductSwiper
          title="🤖 Robotics Kits"
          products={roboticsKits}
          viewAllLink="/products?category=Robotics%20Kits"
          subtitle="Build your own robots"
        />
      </div>

      <div className="container mx-auto px-4 sm:px-6 lg:px-8">
        <ProductSwiper
          title="⭐ Best Sellers"
          products={bestSellers}
          viewAllLink="/products"
          subtitle="Most popular products this month"
        />
      </div>

      <div className="container mx-auto px-4 sm:px-6 lg:px-8">
        <ProductSwiper
          title="✨ New Arrivals"
          products={newArrivals}
          viewAllLink="/products"
          subtitle="Fresh from the lab"
        />
      </div>

      <div className="container mx-auto px-4 sm:px-6 lg:px-8">
        <Newsletter />
      </div>
    </div>
  );
};

export default HomePage;
