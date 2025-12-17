import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  base: "/counter/", // Must match BasePath in C#
  build: {
    outDir: "../Server/wwwroot",
    emptyOutDir: true,
    rollupOptions: {
      output: {
        // Use .mjs extension to avoid SPT's .js file rejection
        entryFileNames: "assets/[name]-[hash].mjs",
        chunkFileNames: "assets/[name]-[hash].mjs",
      },
    },
  },
  server: {
    port: 5173,
    proxy: {
      // Proxy API requests to SPT server during development
      "/counter/api": {
        target: "https://127.0.0.1:6969",
        secure: false, // Accept self-signed cert
        changeOrigin: true,
      },
    },
  },
});
