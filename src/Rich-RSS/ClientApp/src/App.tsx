import { Routes, Route } from "react-router-dom";
import { Sidebar } from "@/components/Sidebar";
import { FeedsPage } from "@/components/FeedsPage";
import { SettingsPage } from "@/components/SettingsPage";

export function App() {
  return (
    <div className="flex h-screen bg-background text-foreground">
      <Sidebar />
      <main className="flex-1 flex flex-col min-w-0">
        <Routes>
          <Route path="/" element={<FeedsPage />} />
          <Route path="/settings" element={<SettingsPage />} />
        </Routes>
      </main>
    </div>
  );
}
