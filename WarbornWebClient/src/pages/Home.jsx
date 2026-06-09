import React from "react"
import { useState } from "react"
import { useEffect } from "react"
import { Link, useNavigate, useLocation } from "react-router-dom"
import { loginUser } from "../services/api"
import { deleteAccount } from "../services/api"
import { useAuth } from "../context/AuthContext"
import "../global.css"
import "./pages-css/Home.css"
import HomeWallpaper from "../assets/home_page_header_img.png"
import { TextInput } from "../components/TextInput"
import { ErrorMessage } from "../components/ErrorMessage"

export const Login = () => {
    const navigate = useNavigate()
    const { login } = useAuth()

    const [form, setForm] = useState({ email: "", password: "", })
    const [error, setError] = useState("")
    const [loading, setLoading] = useState(false)

    const handleField = (field) => (val) => {
        setForm(prev => ({ ...prev, [field]: val }))
    }

    const handleSubmit = async () => {

        setError("")
        setLoading(true)

        if (!form.email.trim()) {
            setError("Email is required")
            setLoading(false)
            return
        }

        if (!form.password.trim()) {
            setError("Password is required")
            setLoading(false)
            return
        }

        try {
            const data = await loginUser({ email: form.email, password: form.password })
            console.log("login response:", data)
            login(data.token, {
                name: data.name,
                role: data.role,
                duelRank: data.duelRank,
                clanId: data.clanId,
                clanName: data.clanName,
                clanRole: data.clanRole,
                createAt: data.createAt
            })
            navigate("/")
        } catch (err) {
            setError(err.message)
        } finally {
            setLoading(false)
        }
    }

    return (
        <div className="login-section" id="login-section">
            <div style={{ fontSize: "2rem" }}>Login</div>
            <br />
            <TextInput
                label="Email:"
                value={form.email}
                onChange={handleField("email")}
                autoComplete="email" />
            <TextInput
                label="Password:"
                value={form.password}
                onChange={handleField("password")}
                type="password" />
            
            <ErrorMessage error={error} />
            <a>forget password?</a>
            <div style={{ alignSelf: "flex-start" }}>
                <button onClick={handleSubmit} disabled={loading}>
                    {loading ? "logging in..." : "Login"}
                </button>
                <button onClick={() => navigate("/register")}>Register</button>
            </div>
        </div>
    )
}

export const LoggedIn = () => {

    const [error, setError] = useState("")
    const { user, logout, token } = useAuth()
    const navigate = useNavigate()

    const handleLogout = () => {
        logout()
        navigate("/")
    }

    const handleDeleteAccount = async () => {

        const confirmed = window.confirm("Are you sure you want to delete your account ?")

        if (!confirmed)
            return

        try {
            await deleteAccount(token)
            logout()
            navigate("/")
        } catch (err) {
            setError(err.message)
        }
    }

    const joinDate = new Date(user.createAt).toLocaleDateString("en-GB")

    return (
        <div className="login-section">
            <div style={{ fontSize: "2rem" }}>User Info</div>
            <ul>
                <li>Name: {user.name ?? "-"}</li>
                <li>Role: {user.role ?? "-"}</li>
                <li>Duel Rank: {user.duelRank ?? "-"} </li>
                <li>Clan: {user.clanName ?? "-"}</li>
                <li>Clan Role: {user.clanRole ?? "-"} </li>
                <li>Member since: {joinDate ?? "-"}</li>
            </ul>
            <button type="button" onClick={handleLogout}>Logout</button>
            <button type="button" onClick={handleDeleteAccount}>Delete User</button>
        </div>
    )
}

const Home = () => {
    const navigate = useNavigate()
    const { isLoggedIn } = useAuth()
    const localtion = useLocation()

    useEffect(() => {
        if (location.hash === "#login-section") {
            const element = document.getElementById("login-section");
            if (element) {
                setTimeout(() => {
                    element.scrollIntoView({ behavior: "smooth" });
                }, 0);
            }
        }
    }, [location]);

    return (
        <div>
            <header className="welcome-text">
                <h1 >WARBORN</h1>
                <h2>Mount & Blade Bannerlord Asia Community</h2>
                <img src={HomeWallpaper} alt="Home Wallpaper" className="HomeWallpaer-img" />
            </header>
            <main>
                <div className="main-content">
                    {isLoggedIn ? <LoggedIn /> : <Login />}
                    <section className="news-section">
                        <div style={{ fontSize: "2rem" }}>News</div>
                    </section>
                </div>
            </main>
        </div>
    )
}

export default Home