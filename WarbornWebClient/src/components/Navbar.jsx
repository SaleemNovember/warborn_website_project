import React from "react"
import "./Navbar.css"
import { Link, useNavigate } from "react-router-dom"
import { MessageCircle } from "lucide-react"
import { useAuth } from "../context/AuthContext"

const Navbar = () => {
    const { user, isLoggedIn, logout } = useAuth()
    const navigate = useNavigate()

    return (
        <>
            <nav className="navbar">
                <Link to="/Home">Home</Link>
                <Link to="/member">Member</Link>
                <Link to="/clan">Clan</Link>
                <Link to="/event">Event</Link>
                <Link to="/leaderboard">Leaderboard</Link>
                <Link to="/joinus">Join Us</Link>
                <span>
                    {isLoggedIn
                        ? <span>{user.name} <button onClick={() => logout()}>Logout</button></span>
                        : <button onClick={() => navigate("/Home#login-section")}>Login</button>
                    }
                </span>
            </nav>

            <hr className="navbar-line" />
        </>
    )
}

export default Navbar