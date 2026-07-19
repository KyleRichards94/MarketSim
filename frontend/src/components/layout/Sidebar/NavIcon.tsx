import type {ReactElement} from "react";

export type NavIconName =
    | "home"
    | "trading"
    | "login"
    | "create-account"
    | "admin"
    | "logout";

const ICONS: Record<NavIconName, ReactElement> = {
    home: (
        <path
            d="M4 10.5 12 4l8 6.5V19a1.5 1.5 0 0 1-1.5 1.5H14v-5.5h-4V20.5H5.5A1.5 1.5 0 0 1 4 19v-8.5Z"
            fill="none"
            stroke="currentColor"
            strokeWidth="1.6"
            strokeLinejoin="round"
        />
    ),
    trading: (
        <>
            <path
                d="M5 17 9 11l4 4 6-9"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
                strokeLinecap="round"
                strokeLinejoin="round"
            />
            <path
                d="M5 19h14"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
                strokeLinecap="round"
            />
        </>
    ),
    login: (
        <>
            <path
                d="M12 5v14"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
                strokeLinecap="round"
            />
            <path
                d="M8 9l4-4 4 4"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
                strokeLinecap="round"
                strokeLinejoin="round"
            />
            <path
                d="M5 19h14"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
                strokeLinecap="round"
            />
        </>
    ),
    "create-account": (
        <>
            <circle
                cx="12"
                cy="8"
                r="3.25"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
            />
            <path
                d="M6.5 19c0-3 2.5-5 5.5-5s5.5 2 5.5 5"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
                strokeLinecap="round"
            />
            <path
                d="M17 8v4M15 10h4"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
                strokeLinecap="round"
            />
        </>
    ),
    admin: (
        <>
            <rect
                x="5"
                y="5"
                width="5.5"
                height="5.5"
                rx="1"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
            />
            <rect
                x="13.5"
                y="5"
                width="5.5"
                height="5.5"
                rx="1"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
            />
            <rect
                x="5"
                y="13.5"
                width="5.5"
                height="5.5"
                rx="1"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
            />
            <rect
                x="13.5"
                y="13.5"
                width="5.5"
                height="5.5"
                rx="1"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
            />
        </>
    ),
    logout: (
        <>
            <path
                d="M12 5v14"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
                strokeLinecap="round"
            />
            <path
                d="M16 15l4-4-4-4"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
                strokeLinecap="round"
                strokeLinejoin="round"
            />
            <path
                d="M8 11H20"
                fill="none"
                stroke="currentColor"
                strokeWidth="1.6"
                strokeLinecap="round"
            />
        </>
    ),
};

export function NavIcon({ name }: { name: NavIconName }) {
    return (
        <span className="ml-nav-icon">
            <svg viewBox="0 0 24 24" aria-hidden="true">
                {ICONS[name]}
            </svg>
        </span>
    );
}
