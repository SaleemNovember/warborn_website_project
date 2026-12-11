import { useEffect } from "react"
import { useLocation } from "react-router-dom"
import LoginForm from "../components/home/LoginForm"
import UserProfileCard from "../components/home/UserProfileCard"
import { useAuth } from "../context/AuthContext"
import { usePageTitle } from "../hooks/usePageTitle"
import "../global.css"
import "./pages-css/Home.css"
import HomeWallpaper from "../assets/home_page_header_img.png"

const Home = () => {
    const { isLoggedIn, user } = useAuth()
    const location = useLocation()

    usePageTitle("Home")

    useEffect(() => {
        if (location.hash !== "#login-section") return

        const element = document.getElementById("login-section")

        element?.scrollIntoView({ behavior: "smooth", block: "start" })
    }, [location.hash, location.key])

    return (
        <div>
            <header className="welcome-text">
                <h1>WARBORN</h1>
                <h2>Mount &amp; Blade Bannerlord Asia Community</h2>
                <img src={HomeWallpaper} alt="" className="home-wallpaper" />
            </header>

            <main>
                <div className="main-content">
                    {isLoggedIn && user ? <UserProfileCard /> : <LoginForm />}

                    <section className="news-section" aria-labelledby="news-heading">
                        <h2 id="news-heading">News</h2>
                    </section>
                </div>
            </main>
        </div>
    )
}

export default Home
