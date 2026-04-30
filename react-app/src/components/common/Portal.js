import { useEffect, useRef } from "react";
import ReactDOM from "react-dom";

const Portal = ({ children, selector = "portal-root" }) => {
  const ref = useRef(null);

  useEffect(() => {
    ref.current = document.getElementById(selector);
    if (!ref.current) {
      const portalRoot = document.createElement("div");
      portalRoot.setAttribute("id", selector);
      document.body.appendChild(portalRoot);
      ref.current = portalRoot;
    }
  }, [selector]);

  return ref.current ? ReactDOM.createPortal(children, ref.current) : null;
};

export default Portal;