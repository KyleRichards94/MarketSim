import type {AuthStatus, RoleMatch} from "@/components/layout/Auth/AuthProvider.tsx";
import type {NavIconName} from "@/components/layout/Sidebar/NavIcon.tsx";

export type NavItemConfig = {
    id: string;
    to: string;
    label: string;
    icon: NavIconName;
    end?: boolean;
    auth?: Exclude<AuthStatus, "loading">;
    roles?: string[];
    match?: RoleMatch;
};

// Single source of truth for app navigation links. Add entries here to extend the sidebar;
// each item is wrapped in <Authorized> when rendered so visibility follows auth + roles.
export const NAV_ITEMS: NavItemConfig[] = [
    { id: "home", to: "/", label: "Home", icon: "home", end: true, roles: [] },
    { id: "play", to: "/play", label: "Play", icon: "trading", roles: [] },
    { id: "trading", to: "/main", label: "Trading", icon: "trading", auth: "authed", roles: [] },
    { id: "login", to: "/login", label: "Login", icon: "login", auth: "anon", roles: [] },
    { id: "create-account", to: "/create-account", label: "Create account", icon: "create-account", auth: "anon", roles: [] },
    { id: "admin-game-types", to: "/admin/game-types", label: "Game types", icon: "admin", roles: ["Admin"] },
];
