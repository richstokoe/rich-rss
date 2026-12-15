import { NavLink } from "react-router-dom";
import { Rss, Settings } from "lucide-react";
import { Separator } from "@/components/ui/separator";
import { cn } from "@/lib/utils";

export function Sidebar() {
  return (
    <aside className="w-64 shrink-0 border-r border-border bg-card flex flex-col h-screen">
      <div className="p-3">
        <h1 className="text-sm font-semibold tracking-tight">Rich_RSS</h1>
      </div>

      <Separator />

      <nav className="p-2 space-y-1">
        <NavLink
          to="/"
          end
          className={({ isActive }) =>
            cn(
              "flex items-center gap-2 rounded-md px-2 py-1.5 text-sm font-medium",
              isActive
                ? "bg-accent text-accent-foreground"
                : "hover:bg-accent/50",
            )
          }
        >
          <Rss className="size-4" />
          Feeds
        </NavLink>
        <NavLink
          to="/settings"
          className={({ isActive }) =>
            cn(
              "flex items-center gap-2 rounded-md px-2 py-1.5 text-sm font-medium",
              isActive
                ? "bg-accent text-accent-foreground"
                : "hover:bg-accent/50",
            )
          }
        >
          <Settings className="size-4" />
          Settings
        </NavLink>
      </nav>
    </aside>
  );
}
