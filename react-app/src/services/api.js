const DELAY = 500;

const simulateDelay = () => new Promise(resolve => setTimeout(resolve, DELAY));

let cachedProducts = null;

const getProducts = async () => {
  if (cachedProducts) return cachedProducts;
  const { products } = await import("../data/products");
  cachedProducts = products;
  return products;
};

export const api = {
  async getProducts() {
    return await getProducts();
  },

  async getProductById(id) {
    const products = await getProducts();
    return products.find(p => p.id === parseInt(id));
  },

  async getProductsByCategory(category) {
    const products = await getProducts();
    return products.filter(p => p.category === category);
  },

  async searchProducts(query) {
    await simulateDelay();
    const products = await getProducts();
    const lowerQuery = query.toLowerCase();
    return products.filter(p => 
      p.name.toLowerCase().includes(lowerQuery) ||
      p.description.toLowerCase().includes(lowerQuery) ||
      p.category.toLowerCase().includes(lowerQuery)
    );
  },

  async getFavoritesCount() {
    const favorites = localStorage.getItem("favorites_guest");
    const favoriteIds = favorites ? JSON.parse(favorites) : [];
    return { count: favoriteIds.length };
  }
};