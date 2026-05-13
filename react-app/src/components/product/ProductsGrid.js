import React from 'react';
import ProductCard from './ProductCard';

const ProductsGrid = () => {
  const sampleProducts = [
    {
      id: 1,
      name: 'AirFlow Pro Max',
      brand: 'NitroGear',
      price: 299.99,
      originalPrice: 399.99,
      discount: 25,
      rating: 4.8,
      reviews: 1247,
      image: 'https://images.unsplash.com/photo-1542291026-7eec264c27ff?w=400&h=400&fit=crop',
      inStock: true,
      isNew: false,
    },
    {
      id: 2,
      name: 'Quantum Runner X',
      brand: 'SpeedTech',
      price: 199.99,
      originalPrice: 249.99,
      discount: 20,
      rating: 4.6,
      reviews: 892,
      image: 'https://images.unsplash.com/photo-1608231387042-66d1773070a5?w=400&h=400&fit=crop',
      inStock: true,
      isNew: true,
    },
    {
      id: 3,
      name: 'Elite Stride',
      brand: 'RunFast',
      price: 159.99,
      originalPrice: null,
      discount: 0,
      rating: 4.4,
      reviews: 534,
      image: 'https://images.unsplash.com/photo-1600185365483-26d7a4cc7519?w=400&h=400&fit=crop',
      inStock: false,
      isNew: false,
    },
  ];

  const handleAddToCart = (product) => {
    console.log('Added to cart:', product);
  };

  const handleQuickView = (product) => {
    console.log('Quick view:', product);
  };

  const handleWishlist = (productId, isWishlisted) => {
    console.log(`Product ${productId} wishlisted: ${isWishlisted}`);
  };

  return (
    <div className="min-h-screen bg-gray-900 p-8">
      <div className="max-w-7xl mx-auto">
        <h2 className="text-2xl font-bold text-white mb-6">Products</h2>
        <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4 gap-6">
          {sampleProducts.map(product => (
            <ProductCard
              key={product.id}
              product={product}
              onAddToCart={handleAddToCart}
              onQuickView={handleQuickView}
              onWishlist={handleWishlist}
              layout="vertical"
              showActions={true}
            />
          ))}
        </div>
      </div>
    </div>
  );
};

export default ProductsGrid;