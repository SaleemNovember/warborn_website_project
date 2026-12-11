import { useState } from "react"
import { NavLink, useNavigate } from "react-router-dom"
import { useAuth } from "../../context/AuthContext"
import "./Navbar.css"

const Navbar = () => {
    const { user, isLoggedIn, logout } = useAuth()
    const navigate = useNavigate()
    const [menuOpen, setMenuOpen] = useState(false)

    const closeMenu = () => setMenuOpen(false)

    const handleLogin = () => {
        closeMenu()
        navigate("/#login-section")
    }

    const handleLogout = () => {
        closeMenu()
        logout()
    }

    return (
        <nav className="navbar" aria-label="Primary">
            <button
                type="button"
                className="navbar__toggle"
                aria-expanded={menuOpen}
                aria-controls="primary-navigation-links"
                onClick={() => setMenuOpen((open) => !open)}
            >
                <span aria-hidden="true">{menuOpen ? "\u2715" : "\u2630"}</span>
                <span className="sr-only">
                    {menuOpen ? "Close navigation menu" : "Open navigation menu"}
                </span>
            </button>

            <div
                id="primary-navigation-links"
                className={`navbar__links ${menuOpen ? "navbar__links--open" : ""}`.trim()}
            >
                <NavLink to="/" end onClick={closeMenu}>Home</NavLink>
                <NavLink to="/member" onClick={closeMenu}>Member</NavLink>
                <NavLink to="/clan" onClick={closeMenu}>Clan</NavLink>
                <NavLink to="/event" onClick={closeMenu}>Event</NavLink>
                <NavLink to="/leaderboard" onClick={closeMenu}>Leaderboard</NavLink>
                <NavLink to="/joinus" onClick={closeMenu}>Join Us</NavLink>

                <div className="navbar__account">
                    {isLoggedIn
                        ? (
                            <>
                                <span className="navbar__user">{user?.name ?? "Member"}</span>
                                <button type="button" onClick={handleLogout}>Logout</button>
                            </>
                        )
                        : <button type="button" onClick={handleLogin}>Login</button>
                    }
                </div>
            </div>
        </nav>
    )
}

export default Navbar
