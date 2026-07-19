import {NavLink, useNavigate} from "react-router-dom";
import {Authorized} from "@/components/layout/Auth/Authorized.tsx";
import {useAuth} from "@/components/layout/Auth/AuthProvider.tsx";
import {NavIcon} from "@/components/layout/Sidebar/NavIcon.tsx";
import {NAV_ITEMS} from "@/components/layout/Sidebar/navItems.ts";
import {useSidebar} from "@/components/layout/Sidebar/SidebarContext.tsx";

export function AppSidebar() {
    const { collapsed } = useSidebar();
    const { logout } = useAuth();
    const navigate = useNavigate();

    function handleLogout() {
        logout();
        navigate("/");
    }

    return (
        <aside
            id="app-sidebar"
            className={`ml-app-sidebar${collapsed ? " collapsed" : ""}`}
            aria-label="Main navigation"
        >
            <div className="ml-app-sidebar-header">
                <p className="ml-section-title mb-0">Navigate</p>
            </div>

            <nav className="ml-app-sidebar-nav">
                {NAV_ITEMS.map((item) => (
                    <Authorized
                        key={item.id}
                        auth={item.auth}
                        roles={item.roles ?? []}
                        match={item.match}
                    >
                        <NavLink
                            to={item.to}
                            end={item.end}
                            title={item.label}
                            className={({ isActive }) =>
                                `ml-app-sidebar-link${isActive ? " active" : ""}`
                            }
                        >
                            <NavIcon name={item.icon} />
                            <span className="ml-app-sidebar-label">{item.label}</span>
                        </NavLink>
                    </Authorized>
                ))}
            </nav>

            <div className="ml-app-sidebar-footer">
                <Authorized auth="authed" roles={[]}>
                    <button
                        type="button"
                        className="ml-btn-outline ml-app-sidebar-action"
                        title="Logout"
                        onClick={handleLogout}
                    >
                        <NavIcon name="logout" />
                        <span className="ml-app-sidebar-label">Logout</span>
                    </button>
                </Authorized>
            </div>
        </aside>
    );
}
