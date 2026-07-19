import {createContext, useCallback, useContext, useMemo, useState, type ReactNode} from "react";

const STORAGE_KEY = "ml-sidebar-collapsed";

type SidebarContextValue = {
    collapsed: boolean;
    toggle: () => void;
};

const SidebarContext = createContext<SidebarContextValue | null>(null);

export function SidebarProvider({ children }: { children: ReactNode }) {
    const [collapsed, setCollapsed] = useState(() => localStorage.getItem(STORAGE_KEY) === "true");

    const toggle = useCallback(() => {
        setCollapsed((previous) => {
            const next = !previous;
            localStorage.setItem(STORAGE_KEY, String(next));
            return next;
        });
    }, []);

    const value = useMemo(() => ({ collapsed, toggle }), [collapsed, toggle]);

    return (
        <SidebarContext.Provider value={value}>
            {children}
        </SidebarContext.Provider>
    );
}

export function useSidebar(): SidebarContextValue {
    const context = useContext(SidebarContext);
    if (!context) {
        throw new Error("useSidebar must be used within SidebarProvider");
    }
    return context;
}
