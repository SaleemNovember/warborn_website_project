import { useEffect, useState } from "react"
import { useLocation, useNavigate } from "react-router-dom"
import { authApi } from "../api/auth"
import { useAuth } from "../context/AuthContext"
import { useAsyncAction } from "../hooks/useAsyncAction"
import { usePageTitle } from "../hooks/usePageTitle"
import { formatDate } from "../utils/formatDate"
import "../global.css"
import "./pages-css/Home.css"
import HomeWallpaper from "../assets/home_page_header_img.png"
import { TextInput } from "../components/TextInput"
import { ErrorMessage } from "../components/ErrorMessage"

export const Login = () => {
    const navigate = useNavigate()
    const location = useLocation()
    const { login } = useAuth()
    const [form, setForm] = useState({ email: "", password: "" })
    const [formError, setFormError] = useState("")

    const { error: requestError, pending, run: submitLogin } = useAsyncAction(
        (payload) => authApi.login(payload),
        {
            onSuccess: (data) => {
                const { token: tokenValue, ...userData } = data

                login(tokenValue, userData)
                navigate(location.state?.from ?? "/", { replace: true })
            },
        }
    )

    const handleField = (field) => (val) => {
        setForm((previous) => ({ ...previous, [field]: val }))
    }

    const handleSubmit = () => {
        setFormError("")

        if (!form.email.trim()) {
            setFormError("Email is required")
            return
        }

        if (!form.password.trim()) {
            setFormError("Password is required")
            return
        }

        submitLogin({ email: form.email, password: form.password })
    }

    const error = formError || requestError?.message || ""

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
                <button onClick={handleSubmit} disabled={pending}>
                    {pending ? "logging in..." : "Login"}
                </button>
                <button onClick={() => navigate("/register")}>Register</button>
            </div>
        </div>
    )
}

export const LoggedIn = () => {
    const { user, logout, token } = useAuth()
    const navigate = useNavigate()

    const { error: deleteError, pending: deleting, run: deleteAccount } = useAsyncAction(
        () => authApi.deleteAccount(token),
        {
            onSuccess: () => {
                logout()
                navigate("/")
            },
        }
    )

    const handleLogout = () => {
        logout()
        navigate("/")
    }

    const handleDeleteAccount = () => {
        const confirmed = window.confirm("Are you sure you want to delete your account ?")

        if (!confirmed) return

        deleteAccount()
    }

    if (!user) return null

    const joinDate = formatDate(user.createAt)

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
            <ErrorMessage error={deleteError?.message} />
            <button type="button" onClick={handleLogout}>Logout</button>
            <button type="button" onClick={handleDeleteAccount} disabled={deleting}>
                {deleting ? "Deleting..." : "Delete User"}
            </button>
        </div>
    )
}

const Home = () => {
    const { isLoggedIn, user } = useAuth()
    const location = useLocation()

    usePageTitle("Home")

    useEffect(() => {
        if (location.hash === "#login-section") {
            const element = document.getElementById("login-section")

            if (element) {
                setTimeout(() => {
                    element.scrollIntoView({ behavior: "smooth" })
                }, 0)
            }
        }
    }, [location])

    return (
        <div>
            <header className="welcome-text">
                <h1 >WARBORN</h1>
                <h2>Mount & Blade Bannerlord Asia Community</h2>
                <img src={HomeWallpaper} alt="Home Wallpaper" className="HomeWallpaer-img" />
            </header>
            <main>
                <div className="main-content">
                    {isLoggedIn && user ? <LoggedIn /> : <Login />}
                    <section className="news-section">
                        <div style={{ fontSize: "2rem" }}>News</div>
                    </section>
                </div>
            </main>
        </div>
    )
}

export default Home
